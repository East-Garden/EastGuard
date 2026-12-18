using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EastGuard.Analysis.Rules;
using EastGuard.Cli.Catalog;
using EastGuard.Cli.Runs;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Cli.Scanning;

internal sealed class SourceScan
{
    private readonly AnalysisRun _run;
    private readonly Dictionary<string, IReadOnlyList<Observation>> _cache = [];

    public SourceScan(AnalysisRun run, AnalysisRun? previous)
    {
        _run = run;

        if (previous is { Complete: true } && previous.Engine == run.Engine)
        {
            foreach (var file in previous.Files.Where(f => f.Rules.Length > 0))
            {
                _cache[file.CacheKey] = file.Syntax;
            }
        }
    }

    public void Analyze(SourceInput input, CancellationToken cancellationToken)
    {
        var root = input.Root;
        var path = root.SyntaxTree.FilePath;
        var options = (CSharpParseOptions)root.SyntaxTree.Options;
        var text = root.SyntaxTree.GetText(cancellationToken);
        var project = input.Project?.Name ?? "";

        if (input.Style.IsGenerated(path, root))
        {
            _run.Files.Add(new FileResult(path, project, "", true, [], []));

            return;
        }

        if (input.Model != null && MigrationContext.HasDesigner(root, input.Model, cancellationToken))
        {
            _run.Files.Add(new FileResult(path, project, "", false, [], [], ExcludedMigration: true));

            return;
        }

        var hash = GetKey(options, text);

        if (_cache.TryGetValue(hash, out var syntax))
        {
            _run.CacheHits++;
        }
        else
        {
            var checks = SyntaxChecks.Analyze(root, text, cancellationToken);
            var reviews = ReviewChecks.Analyze(root, cancellationToken);
            syntax = checks
                .Concat(reviews)
                .OrderBy(o => o.Start)
                .ToArray();
        }

        var supportsNamespaces = options.LanguageVersion >= LanguageVersion.CSharp10;
        var rules = RuleCatalog.Current.Active
            .Concat(_run.ExperimentalNaming ? RuleCatalog.Current.Experimental : [])
            .Where(g => g.Scope is not ("razor" or "project" or "profile"))
            .Where(g => g.Scope != "semantic" || input.Model != null || g.SyntaxReview)
            .Where(g => g.Scope != "workspace" || input.RootNamespace != null)
            .SelectMany(g => g.Ids)
            .Where(id => id != "STR-03" || supportsNamespaces)
            .ToArray();

        _run.Files.Add(new FileResult(path, project, hash, false, rules, syntax));

        if (!supportsNamespaces)
        {
            var note = $"{project} uses an older language version. STR-03 requires C# 10 or later.";

            if (!_run.Notes.Contains(note))
            {
                _run.Notes.Add(note);
            }
        }

        var document = DocumentChecks.Analyze(
            root, text, input.Style, input.Project?.Path, input.RootNamespace, cancellationToken);

        foreach (var observation in syntax.Concat(document))
        {
            if (!supportsNamespaces && observation.Id is "EG0005" or "EG0007")
            {
                continue;
            }

            AddFinding(input, observation, text, cancellationToken);
        }

        if (input.Model == null)
        {
            foreach (var observation in SemanticChecks.ReviewUnboundCalls(root, cancellationToken))
            {
                AddFinding(input, observation, text, cancellationToken);
            }
        }
        else
        {
            var linq = LinqCheck.Analyze(root, input.Model, cancellationToken);
            var checks = SemanticChecks.Analyze(root, input.Model, cancellationToken, input.Projects);
            var semantic = linq.Concat(checks);

            foreach (var observation in semantic)
            {
                AddFinding(input, observation, text, cancellationToken);
            }

            if (_run.ExperimentalNaming)
            {
                foreach (var review in NamingChecks.Analyze(root, input.Model, cancellationToken))
                {
                    var identifier = review.Identifier;
                    var observation = new Observation(review.Id, identifier.Start, identifier.Length);
                    AddFinding(input, observation, text, cancellationToken, review);
                }
            }
        }
    }

    private static string GetKey(CSharpParseOptions options, SourceText text)
    {
        var settings = new ParseSettings(
            options.LanguageVersion,
            options.Kind,
            options.DocumentationMode,
            options.PreprocessorSymbolNames.Order(StringComparer.Ordinal),
            options.Features.OrderBy(pair => pair.Key, StringComparer.Ordinal));
        var config = JsonSerializer.Serialize(settings);
        var bytes = Encoding.Unicode.GetBytes(text.ToString());
        var hash = Convert.ToHexString(SHA256.HashData(bytes));

        var keyBytes = SHA256.HashData(Encoding.UTF8.GetBytes(config + hash));

        return Convert.ToHexString(keyBytes);
    }

    private void AddFinding(
        SourceInput input,
        Observation observation,
        SourceText text,
        CancellationToken cancellationToken,
        NamingReview? review = null)
    {
        var group = RuleCatalog.Current.GetRule(observation.Id);
        var check = group.Checks.Single(c => c.Id == observation.Id);
        var conflict = input.Style.FindConflict(observation.Id);
        var position = text.Lines.GetLinePosition(observation.Start);
        var symbol = FindSymbol(input, observation.Start, cancellationToken);

        _run.Findings.Add(new Finding
        {
            Id = check.Id,
            Rule = group.Ids.Single(),
            Kind = conflict != null || check.ReviewOnly || !group.CanReportViolation ? "review" : "violation",
            Project = input.Project?.Name ?? "",
            ProjectPath = input.Project?.Path,
            Framework = input.Project?.Framework,
            File = input.Root.SyntaxTree.FilePath,
            Line = position.Line + 1,
            Column = position.Character + 1,
            Length = observation.Length,
            Symbol = symbol,
            Message = review?.Message ?? check.Message,
            Evidence = review?.Evidence.Select(span =>
            {
                var location = text.Lines.GetLinePosition(span.Start);

                return new EvidencePosition(location.Line + 1, location.Character + 1, span.Length);
            }).ToArray(),
            Conflict = conflict
        });
    }

    private static string? FindSymbol(SourceInput input, int start, CancellationToken cancellationToken)
    {
        if (input.Model == null)
        {
            return null;
        }

        var node = input.Root.FindToken(start).Parent;

        while (node != null && node is not CompilationUnitSyntax)
        {
            if (node is MemberDeclarationSyntax or LocalFunctionStatementSyntax)
            {
                var symbol = input.Model.GetDeclaredSymbol(node, cancellationToken);

                if (symbol != null)
                {
                    return symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
                }
            }

            node = node.Parent;
        }

        return null;
    }

    private sealed record ParseSettings(
        LanguageVersion Language,
        SourceCodeKind Kind,
        DocumentationMode Documentation,
        IEnumerable<string> Symbols,
        IEnumerable<KeyValuePair<string, string>> Features);
}

internal sealed record SourceInput(
    CompilationUnitSyntax Root,
    Runs.ProjectInfo? Project,
    FileStyle Style,
    SemanticModel? Model,
    string? RootNamespace = null,
    ProjectAssemblies? Projects = null);
