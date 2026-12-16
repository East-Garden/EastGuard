using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static partial class ReviewChecks
{
    private static void CheckFrameworks(SyntaxNode node, List<Observation> results)
    {
        switch (node)
        {
            case InvocationExpressionSyntax call:
                if (Name(call) is "CreateDbContext" or "CreateDbContextAsync" &&
                    call.Ancestors().OfType<LocalDeclarationStatementSyntax>()
                        .Any(l => l.UsingKeyword == default))
                {
                    Add(results, "EG0192", call.GetFirstToken());
                }

                if (Name(call) is "ToListAsync" or "SingleOrDefaultAsync" or "FirstOrDefaultAsync" &&
                    !Chain(call).Contains("AsNoTracking") && call.Expression is MemberAccessExpressionSyntax)
                {
                    Add(results, "EG0193", call.GetFirstToken());
                }

                if (Name(call) is "Select" && Chain(call).FirstOrDefault() == "ToList")
                {
                    Add(results, "EG0195", call.GetFirstToken());
                }

                if (Name(call) is "Where" && Lambda(call)?.Body is BinaryExpressionSyntax filter &&
                    filter.IsKind(SyntaxKind.LogicalOrExpression) && filter.DescendantNodes().Any(n => n.IsKind(SyntaxKind.NullLiteralExpression)))
                {
                    Add(results, "EG0196", call.GetFirstToken());
                }

                if (Name(call) is "FirstOrDefaultAsync" or "FirstAsync" &&
                    !Chain(call).Any(n => n is "OrderBy" or "OrderByDescending"))
                {
                    Add(results, "EG0197", call.GetFirstToken());
                }

                if (Name(call) is "Update" && Calls(call).Any(c => Name(c) is "Find" or "FindAsync"))
                {
                    Add(results, "EG0198", call.GetFirstToken());
                }

                if (Name(call) is "Entity" && call.Ancestors().OfType<MethodDeclarationSyntax>()
                    .Any(m => m.Identifier.ValueText == "OnModelCreating"))
                {
                    Add(results, "EG0200", call.GetFirstToken());
                }

                if (Name(call) is "FromSql" or "FromSqlRaw" or "FromSqlInterpolated" or "ExecuteSqlRaw" or "ExecuteSqlRawAsync" or "ExecuteSqlInterpolated")
                {
                    Add(results, "EG0201", call.GetFirstToken());
                }

                if (Name(call) is "AddScoped" or "AddTransient" or "AddSingleton" && InType(call, "Startup"))
                {
                    Add(results, "EG0162", call.GetFirstToken());
                }

                if (Name(call) is "Send" or "Publish" && call.Expression is MemberAccessExpressionSyntax dispatch &&
                    Name(dispatch.Expression).TrimStart('_') == "mediator")
                {
                    Add(results, "EG0209", call.GetFirstToken());
                }

                if (Name(call) is "EnsureSuccessStatusCode")
                {
                    Add(results, "EG0221", call.GetFirstToken());
                }

                if (Name(call) is "IsModified")
                {
                    Add(results, "EG0242", call.GetFirstToken());
                }

                if (Name(call) is "AddFluentValidation" or "AddFluentValidationAutoValidation")
                {
                    Add(results, "EG0238", call.GetFirstToken());
                }

                if (Name(call) is "AddScoped" or "AddTransient" && call.Expression.DescendantNodes().OfType<IdentifierNameSyntax>()
                    .Any(n => Name(n).EndsWith("ViewModel", StringComparison.Ordinal)))
                {
                    Add(results, "EG0231", call.GetFirstToken());
                }

                if (Name(call) is "Contains" or "StartsWith" && call.Expression is MemberAccessExpressionSyntax message &&
                    Name(message.Expression) is "Detail" or "Message")
                {
                    Add(results, "EG0218", call.GetFirstToken());
                }

                break;
            case ObjectCreationExpressionSyntax creation:
                if (Name(creation.Type) == "HttpClient")
                {
                    Add(results, "EG0219", creation.GetFirstToken());
                }

                if (InType(creation, "Client") && Name(creation.Type).EndsWith("Model", StringComparison.Ordinal))
                {
                    Add(results, "EG0223", creation.GetFirstToken());
                }

                break;
            case ParameterSyntax parameter:
                if (InType(parameter, "Controller") && (Name(parameter.Type).EndsWith("Repository", StringComparison.Ordinal) ||
                    Name(parameter.Type).EndsWith("DbContext", StringComparison.Ordinal)))
                {
                    Add(results, "EG0213", parameter.GetFirstToken());
                }

                if (InType(parameter, "Service") && Name(parameter.Type).EndsWith("Service", StringComparison.Ordinal))
                {
                    Add(results, "EG0205", parameter.GetFirstToken());
                }

                if (InType(parameter, "Service") && parameter.Parent?.Parent is ConstructorDeclarationSyntax or ClassDeclarationSyntax &&
                    Name(parameter.Type).EndsWith("Repository", StringComparison.Ordinal))
                {
                    Add(results, "EG0161", parameter.GetFirstToken());
                }

                break;
            case MethodDeclarationSyntax m:
                if (InType(m, "Entity") && m.Identifier.ValueText == "ToModel")
                {
                    Add(results, "EG0194", m.Identifier);
                }

                if (m.Identifier.ValueText == "OnInitializedAsync" && Calls(m).Any())
                {
                    Add(results, "EG0233", m.Identifier);
                }

                if (m.Identifier.ValueText == "OnParametersSetAsync" && WritesAfterAwait(m))
                {
                    Add(results, "EG0234", m.Identifier);
                }

                if (m.Identifier.ValueText == "OnSelected" && Calls(m).Any(c => Name(c) is "Save" or "SaveAsync" or "DeleteAsync"))
                {
                    Add(results, "EG0228", m.Identifier);
                }

                if (m.Identifier.ValueText is "OnParametersSet" or "OnParametersSetAsync" &&
                    m.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                        .Any(o => Name(o.Type).EndsWith("FormModel", StringComparison.Ordinal)))
                {
                    Add(results, "EG0236", m.Identifier);
                }

                if (m.Identifier.ValueText is "HandleValidSubmit" or "OnValidSubmitAsync" &&
                    m.DescendantNodes().OfType<AwaitExpressionSyntax>()
                        .Any() && !m.DescendantNodes().OfType<FinallyClauseSyntax>()
                        .Any())
                {
                    Add(results, "EG0244", m.Identifier);
                }

                if (m.DescendantNodes().OfType<SwitchStatementSyntax>()
                    .Any(s => Name(s.Expression) == "Type" &&
                    !s.Sections.SelectMany(x => x.Labels)
                        .OfType<DefaultSwitchLabelSyntax>()
                        .Any()))
                {
                    Add(results, "EG0222", m.Identifier);
                }

                break;
            case ClassDeclarationSyntax t:
                if (t.Identifier.ValueText.EndsWith("FormModel", StringComparison.Ordinal) &&
                    t.Members.OfType<PropertyDeclarationSyntax>()
                        .Any(p => !Mutable(p)))
                {
                    Add(results, "EG0235", t.Identifier);
                }

                if (t.Identifier.ValueText.EndsWith("Repository", StringComparison.Ordinal) && t.Modifiers.Any(SyntaxKind.PublicKeyword))
                {
                    Add(results, "EG0204", t.Identifier);
                }

                if (RepeatedResult(t))
                {
                    Add(results, "EG0168", t.Identifier);
                }

                break;
        }
    }

    private static void CheckTest(MethodDeclarationSyntax method, List<Observation> results)
    {
        var nodes = method.DescendantNodes().ToArray();
        var calls = nodes.OfType<InvocationExpressionSyntax>()
            .ToArray();
        var accesses = nodes.OfType<MemberAccessExpressionSyntax>();

        if (calls.Any(c => Name(c) is "VerifyAll"))
        {
            Add(results, "EG0257", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "GetMethod"))
        {
            Add(results, "EG0258", method.Identifier);
        }

        if (nodes.OfType<VariableDeclaratorSyntax>()
            .Any(v => v.Identifier.ValueText == "sut"))
        {
            Add(results, "EG0265", method.Identifier);
        }

        if (accesses.Any(a => a.ToString() == "MockBehavior.Strict"))
        {
            Add(results, "EG0270", method.Identifier);
        }

        if (accesses.Any(IsClock) || calls.Any(c => c.Expression.ToString() == "Guid.NewGuid") ||
                nodes.OfType<ObjectCreationExpressionSyntax>()
                    .Any(o => Name(o.Type) == "Random"))
        {
            Add(results, "EG0272", method.Identifier);
        }

        if (calls.Any(c => c.ArgumentList.Arguments.Count(a => IsBoolean(a.Expression)) >= 3))
        {
            Add(results, "EG0273", method.Identifier);
        }

        if (accesses.Any(IsClock))
        {
            Add(results, "EG0274", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "Throws" or "ThrowsAsync" &&
                c.Expression is MemberAccessExpressionSyntax { Name: GenericNameSyntax g } &&
                g.TypeArgumentList.Arguments.Any(a => Name(a) == "Exception")))
        {
            Add(results, "EG0275", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "UseInMemoryDatabase"))
        {
            Add(results, "EG0276", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "EnsureCreated" or "EnsureCreatedAsync"))
        {
            Add(results, "EG0277", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "Rollback" or "RollbackAsync"))
        {
            Add(results, "EG0278", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "Find" or "FindAsync" && calls.Any(s => IsSave(s) && s.SpanStart < c.SpanStart)))
        {
            Add(results, "EG0280", method.Identifier);
        }

        if (nodes.OfType<ObjectCreationExpressionSyntax>()
            .Any(o => Name(o.Type).EndsWith("Controller", StringComparison.Ordinal)))
        {
            Add(results, "EG0283", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "ConfigureTestServices"))
        {
            Add(results, "EG0284", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "GetFromJsonAsync" or "ReadFromJsonAsync" &&
                c.Expression.DescendantNodes().OfType<IdentifierNameSyntax>()
                    .Any(n => Name(n).EndsWith("Dto", StringComparison.Ordinal))))
        {
            Add(results, "EG0285", method.Identifier);
        }

        if (calls.Any(c => Name(c) == "Serialize" && c.ArgumentList.Arguments.Any(a =>
                a.Expression is ObjectCreationExpressionSyntax o && Name(o.Type).EndsWith("Dto", StringComparison.Ordinal))))
        {
            Add(results, "EG0287", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "MarkupMatches"))
        {
            Add(results, "EG0291", method.Identifier);
        }

        if (calls.Any(c => Name(c) is "Locator" or "QuerySelector" or "Nth"))
        {
            Add(results, "EG0292", method.Identifier);
        }

        if (HasAttribute(method, "TestMethod", "Test", "TestCase"))
        {
            Add(results, "EG0261", method.Identifier);
        }

        var testNameParts = method.Identifier.ValueText.Split('_');

        if (testNameParts.Length != 3 || testNameParts.Any(part => part.Length == 0))
        {
            Add(results, "EG0263", method.Identifier);
        }

        if (method.Parent is ClassDeclarationSyntax type && type.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            Add(results, "EG0266", method.Identifier);
        }

        if (method.Parent is ClassDeclarationSyntax { BaseList: { } bases } &&
            bases.Types.Any(t => Name(t.Type).EndsWith("Base", StringComparison.Ordinal)))
        {
            Add(results, "EG0267", method.Identifier);
        }
    }

    private static IEnumerable<string> Chain(InvocationExpressionSyntax call)
    {
        while (call.Expression is MemberAccessExpressionSyntax { Expression: InvocationExpressionSyntax previous })
        {
            yield return Name(previous);
            call = previous;
        }
    }

    private static bool WritesAfterAwait(MethodDeclarationSyntax method)
    {
        var first = method.DescendantNodes().OfType<AwaitExpressionSyntax>()
            .FirstOrDefault();

        return first != null && method.DescendantNodes().OfType<AssignmentExpressionSyntax>()
            .Any(a => a.SpanStart > first.Span.End);
    }

    private static bool RepeatedResult(ClassDeclarationSyntax type)
    {
        if (!type.Identifier.ValueText.EndsWith("Result", StringComparison.Ordinal) || type.Parent == null)
        {
            return false;
        }

        var shape = Shape(type).ToArray();

        return shape.Length > 0 && type.Parent.ChildNodes().OfType<ClassDeclarationSyntax>()
            .TakeWhile(t => t != type)
            .Any(t => t.Identifier.ValueText.EndsWith("Result", StringComparison.Ordinal) && Shape(t).SequenceEqual(shape));
    }

    private static IEnumerable<string> Shape(ClassDeclarationSyntax type)
    {
        return type.Members.OfType<PropertyDeclarationSyntax>()
            .Select(p => $"{p.Type} {p.Identifier}");
    }
}
