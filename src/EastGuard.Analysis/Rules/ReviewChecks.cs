using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static partial class ReviewChecks
{
    public static IReadOnlyList<Observation> Analyze(CompilationUnitSyntax root, CancellationToken token)
    {
        var results = new List<Observation>();

        foreach (var node in root.DescendantNodesAndSelf())
        {
            token.ThrowIfCancellationRequested();

            if (node.ContainsDiagnostics)
            {
                continue;
            }

            CheckLayout(node, results);
            CheckFlow(node, results);
            CheckContracts(node, results);
            CheckFrameworks(node, results);

            if (node is MethodDeclarationSyntax method && IsTest(method))
            {
                CheckTest(method, results);
            }
        }

        foreach (var trivia in root.DescendantTrivia())
        {
            token.ThrowIfCancellationRequested();

            if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
            {
                continue;
            }

            var comment = trivia.ToString().Trim('/', '*', ' ');

            if (comment.StartsWith("TODO", StringComparison.OrdinalIgnoreCase))
            {
                results.Add(new Observation("EG0310", trivia.SpanStart, trivia.Span.Length));
            }

            if (comment.ToLowerInvariant() is "arrange" or "act" or "assert")
            {
                results.Add(new Observation("EG0306", trivia.SpanStart, trivia.Span.Length));

                if (trivia.Token.Parent?.AncestorsAndSelf().OfType<MethodDeclarationSyntax>()
                    .Any(IsTest) == true)
                {
                    results.Add(new Observation("EG0264", trivia.SpanStart, trivia.Span.Length));
                }
            }
        }

        return results.OrderBy(o => o.Start)
            .ToArray();
    }

    private static void Add(List<Observation> results, string id, SyntaxToken token)
    {
        if (!token.IsMissing && token.Span.Length > 0)
        {
            results.Add(new Observation(id, token.SpanStart, token.Span.Length));
        }
    }

    private static string Name(SyntaxNode? node)
    {
        return node switch
        {
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            QualifiedNameSyntax qualified => Name(qualified.Right),
            MemberAccessExpressionSyntax access => Name(access.Name),
            MemberBindingExpressionSyntax binding => Name(binding.Name),
            InvocationExpressionSyntax call => Name(call.Expression),
            NullableTypeSyntax nullable => Name(nullable.ElementType),
            _ => ""
        };
    }

    private static bool HasAttribute(MemberDeclarationSyntax member, params string[] names)
    {
        return member.AttributeLists.SelectMany(list => list.Attributes)
            .Any(a => names.Any(n => Name(a.Name) == n || Name(a.Name) == n + "Attribute"));
    }

    private static bool IsTest(MethodDeclarationSyntax method)
    {
        return HasAttribute(method, "Fact", "Theory", "Test", "TestMethod", "TestCase");
    }

    private static bool InType(SyntaxNode node, string suffix)
    {
        return node.Ancestors().OfType<TypeDeclarationSyntax>()
            .FirstOrDefault()?
            .Identifier.ValueText.EndsWith(suffix, StringComparison.Ordinal) == true;
    }

    private static IEnumerable<InvocationExpressionSyntax> Calls(SyntaxNode node)
    {
        return node.DescendantNodes().OfType<InvocationExpressionSyntax>();
    }

    private static bool IsClock(MemberAccessExpressionSyntax access)
    {
        return Name(access.Expression) is "DateTime" or "DateTimeOffset" &&
            Name(access) is "Now" or "UtcNow" or "Today";
    }
}
