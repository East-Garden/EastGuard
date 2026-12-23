using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Browser;

internal sealed record SingleFileReport(
    string? Issue,
    decimal? Score,
    string[] Scored,
    string[] Reviews,
    Entry[] Findings)
{
    private static readonly FileStyle Style = new(null, null, null);
    private static readonly RuleGroup[] Rules = RuleCatalog.Current.Active
        .Where(group => group.Scope is "syntax" or "document" || group.SyntaxReview)
        .ToArray();

    public static SingleFileReport Analyze(string source, string fileName)
    {
        if (source.Length > 100_000)
        {
            return Incomplete("Choose a smaller C# file (up to 100,000 characters).");
        }

        var tree = CSharpSyntaxTree.ParseText(source, path: fileName);
        var root = tree.GetCompilationUnitRoot();

        if (Style.IsGenerated(fileName, root))
        {
            return Incomplete("EastGuard skips generated files. Choose a handwritten C# file.");
        }

        var errors = tree.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Take(10)
            .Select(ToError)
            .ToArray();

        if (errors.Length > 0)
        {
            return Incomplete("Fix the C# syntax to see your EastGuard readability score. Showing up to 10 errors.", errors);
        }

        if (root.Members.Count == 0)
        {
            return Incomplete("Enter a C# declaration or statement to check.");
        }

        var rules = Rules
            .Where(group => fileName.Length > 0 || !group.Ids.Contains("STR-08"))
            .ToArray();
        var scored = rules
            .Where(IsScored)
            .SelectMany(group => group.Ids)
            .ToArray();
        var reviews = rules
            .SelectMany(group => group.Ids)
            .Except(scored)
            .ToArray();
        var findings = Collect(root)
            .OrderBy(item => item.Start)
            .Select(ToEntry)
            .ToArray();
        var failed = findings
            .Where(item => item.Kind == "violation")
            .Select(item => item.Rule)
            .Distinct()
            .Count();
        var score = decimal.Round(100m * (scored.Length - failed) / scored.Length, 2, MidpointRounding.AwayFromZero);

        return new SingleFileReport(null, score, scored, reviews, findings);
    }

    private static bool IsScored(RuleGroup group)
    {
        return group.CanReportViolation && group.Scope != "semantic";
    }

    private static IEnumerable<Observation> Collect(CompilationUnitSyntax root)
    {
        var text = root.SyntaxTree.GetText();
        var token = CancellationToken.None;
        var syntax = SyntaxChecks.Analyze(root, text, token);
        var reviews = ReviewChecks.Analyze(root, token);
        var document = DocumentChecks.Analyze(root, text, Style, null, null, token);
        var calls = SemanticChecks.ReviewUnboundCalls(root, token);

        return syntax
            .Concat(reviews)
            .Concat(document)
            .Concat(calls);
    }

    private static Entry ToEntry(Observation item)
    {
        var rule = RuleCatalog.Current.GetRule(item.Id);
        var check = rule.Checks.Single(check => check.Id == item.Id);
        var kind = IsScored(rule) && !check.ReviewOnly ? "violation" : "review";

        return new Entry(item.Id, rule.Ids.Single(), kind, item.Start, item.Length,
            check.Message, check.Reason, rule.Action);
    }

    private static Entry ToError(Diagnostic diagnostic)
    {
        var span = diagnostic.Location.SourceSpan;

        return new Entry(diagnostic.Id, null, "error", span.Start, span.Length, diagnostic.GetMessage(), null, null);
    }

    private static SingleFileReport Incomplete(string issue, params Entry[] errors)
    {
        return new SingleFileReport(issue, null, [], [], errors);
    }
}

internal sealed record Entry(
    string Id,
    string? Rule,
    string Kind,
    int Start,
    int Length,
    string Message,
    string? Reason,
    string? Action);
