using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.CodeFixes;

internal sealed partial class FixSite
{
    private Document? AddNamespace()
    {
        if (_root.Members.Any(m => m is not (BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)) ||
            _root.ContainsDirectives || _root.SyntaxTree.Options.Kind != SourceCodeKind.Regular)
        {
            return null;
        }

        var project = Document.Project;
        var options = project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GlobalOptions;
        var root = options.TryGetValue("build_property.RootNamespace", out var value) ? value : project.DefaultNamespace;

        if (string.IsNullOrWhiteSpace(root))
        {
            return null;
        }

        var name = string.Join(".", new[] { root }.Concat(Document.Folders));
        var first = _root.Members.First();

        return name.Split('.').All(SyntaxFacts.IsValidIdentifier)
            ? Insert(first.FullSpan.Start, $"namespace {name};{_newline}{_newline}")
            : null;
    }

    private Document? InitOnly(PropertyDeclarationSyntax property)
    {
        var setter = property.AccessorList?.Accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.SetAccessorDeclaration));

        return setter is { Body: null, ExpressionBody: null }
            ? Change(new TextChange(setter.Keyword.Span, "init"))
            : null;
    }

    private Document? Visibility(TypeDeclarationSyntax type, string visibility)
    {
        if (type.Modifiers.Any(SyntaxKind.PartialKeyword) || type.Modifiers.Any(SyntaxKind.ProtectedKeyword))
        {
            return null;
        }

        var access = type.Modifiers.FirstOrDefault(t => t.IsKind(SyntaxKind.PublicKeyword) || t.IsKind(SyntaxKind.InternalKeyword));

        return access != default ? Change(new TextChange(access.Span, visibility)) : null;
    }

    private Document? InstanceProperty(PropertyDeclarationSyntax property)
    {
        var modifier = property.Modifiers.First(t => t.IsKind(SyntaxKind.StaticKeyword));
        var gap = Gap(modifier, modifier.GetNextToken());
        var remove = White(gap) ? TextSpan.FromBounds(modifier.SpanStart, gap.End) : modifier.Span;

        return property.AccessorList?.Accessors.All(a => a.Body == null && a.ExpressionBody == null) == true
            ? Change(new TextChange(remove, ""))
            : null;
    }

    private Document? OrderMembers(ClassDeclarationSyntax type)
    {
        // Field and auto-property initializers run in declaration order. Never change their relative order.
        var ranked = type.Members.Where(ShouldMove)
            .ToArray();
        var ordered = ranked.OrderBy(MemberOrder.Rank)
            .ThenBy(m => _diagnostic.Id != "EG0330" ? 0 : m switch
            {
                PropertyDeclarationSyntax { Identifier.ValueText: "Id" } => -1,
                PropertyDeclarationSyntax { ExpressionBody: not null } => 1,
                _ => 0
            })
            .ToArray();
        var members = type.Members.ToArray();
        var index = 0;

        for (var i = 0; i < members.Length; i++)
        {
            if (ShouldMove(members[i]))
            {
                members[i] = ordered[index++];
            }
        }

        if (ranked.SequenceEqual(ordered) || !type.Members.Where(Initialized)
            .SequenceEqual(members.Where(Initialized)))
        {
            return null;
        }

        // Reparse after moving trivia with its member, including any end-of-line comments.
        var text = string.Concat(members.Select(m => m.ToFullString()));

        return Change(new TextChange(type.Members.FullSpan, text));
    }

    private bool ShouldMove(MemberDeclarationSyntax member) => _diagnostic.Id switch
    {
        "EG0324" => MemberOrder.Rank(member) is 6 or 8,
        "EG0330" => member is PropertyDeclarationSyntax,
        _ => MemberOrder.Rank(member) > 0
    };

    private static bool Initialized(MemberDeclarationSyntax member)
    {
        return member is PropertyDeclarationSyntax { Initializer: not null } ||
            member is BaseFieldDeclarationSyntax field && field.Declaration.Variables.Any(v => v.Initializer != null);
    }

    private Document? LiftFunction(LocalFunctionStatementSyntax local, SemanticModel model)
    {
        if (local.Parent is not BlockSyntax || local.FirstAncestorOrSelf<MethodDeclarationSyntax>() is not { } method ||
            method.Parent is not ClassDeclarationSyntax type || local.AttributeLists.Count > 0 ||
            local.Modifiers.Any(SyntaxKind.ExternKeyword) ||
            model.GetDeclaredSymbol(type, Cancellation) is not { } containingType ||
            model.GetDeclaredSymbol(local, Cancellation) is not IMethodSymbol function ||
            !string.IsNullOrWhiteSpace(local.GetLeadingTrivia().ToFullString()) ||
            !string.IsNullOrWhiteSpace(local.GetTrailingTrivia().ToFullString()))
        {
            return null;
        }

        // Adding a class method can redirect existing calls to an inherited member.
        for (var current = containingType; current != null; current = current.BaseType)
        {
            if (!current.GetMembers(local.Identifier.ValueText).IsEmpty)
            {
                return null;
            }
        }

        if (WouldShadowName(containingType, function, model))
        {
            return null;
        }

        // A captured name, including a sibling local function, could bind to a class member after the move.
        if (local.DescendantNodes().OfType<SimpleNameSyntax>()
            .Select(n => model.GetSymbolInfo(n, Cancellation).Symbol)
            .Any(s => s is ILocalSymbol or IParameterSymbol or ITypeParameterSymbol or
                IMethodSymbol { MethodKind: MethodKind.LocalFunction } &&
                !s.Locations.Any(l => l.SourceTree == _root.SyntaxTree && local.Span.Contains(l.SourceSpan))))
        {
            return null;
        }

        var indent = Indent(method.SpanStart);
        var modifiers = local.Modifiers.Any(SyntaxKind.StaticKeyword) ? "private " : "private static ";
        var body = indent + modifiers + local;
        var line = Line(local.SpanStart);
        var end = Line(local.Span.End);
        var remove = White(TextSpan.FromBounds(line.Start, local.SpanStart)) &&
            White(TextSpan.FromBounds(local.Span.End, end.End))
            ? TextSpan.FromBounds(line.Start, end.EndIncludingLineBreak)
            : local.Span;

        return Change(new TextChange(remove, ""),
            new TextChange(new TextSpan(method.FullSpan.End, 0), _newline + body + _newline));
    }

    private bool WouldShadowName(INamedTypeSymbol type, IMethodSymbol function, SemanticModel model)
    {
        // Each partial declaration can import different static methods. Only existing
        // references to the local function itself are safe to rebind to the new member.
        foreach (var part in type.DeclaringSyntaxReferences)
        {
            var declaration = part.GetSyntax(Cancellation);
            var partModel = part.SyntaxTree == model.SyntaxTree
                ? model
                : model.Compilation.GetSemanticModel(part.SyntaxTree);

            foreach (var name in declaration.DescendantNodes().OfType<SimpleNameSyntax>())
            {
                Cancellation.ThrowIfCancellationRequested();

                if (name.Identifier.ValueText != function.Name ||
                    name.Parent is MemberAccessExpressionSyntax access && access.Name == name ||
                    name.Parent is MemberBindingExpressionSyntax)
                {
                    continue;
                }

                var existing = partModel.GetSymbolInfo(name, Cancellation).Symbol;

                if (!SymbolEqualityComparer.Default.Equals(existing?.OriginalDefinition, function))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private Document? DocumentThrows(MethodDeclarationSyntax method, SemanticModel model)
    {
        var exceptions = new HashSet<string>();

        foreach (var statement in method.DescendantNodes().OfType<ThrowStatementSyntax>())
        {
            if (statement.Expression is not ObjectCreationExpressionSyntax creation ||
                statement.Ancestors().TakeWhile(a => a != method)
                    .Any(a => a is TryStatementSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) ||
                model.GetTypeInfo(creation, Cancellation).Type is not INamedTypeSymbol { IsGenericType: false } type)
            {
                return null;
            }

            var guard = statement.Parent is BlockSyntax { Statements.Count: 1 } block ? (SyntaxNode)block : statement;

            if (guard.Parent is not IfStatementSyntax { Condition: { } condition } branch ||
                branch.Parent != method.Body || !Plain(condition) || condition.ToString().Contains("\n"))
            {
                return null;
            }

            var check = System.Security.SecurityElement.Escape(condition.ToString());
            exceptions.Add($"/// <exception cref=\"{type}\">Thrown when <c>{check}</c> is true.</exception>");
        }

        var indent = Indent(method.SpanStart);
        var prefix = White(TextSpan.FromBounds(Line(method.SpanStart).Start, method.SpanStart)) ? "" : _newline + indent;

        return exceptions.Count == 0 ? null : Insert(method.SpanStart,
            prefix + string.Join(_newline + indent, exceptions) + _newline + indent);
    }
}
