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
    private readonly IBoundSourceCollector? _collector;
    private readonly Dictionary<string, IReadOnlyList<Observation>> _cache = [];

    public SourceScan(AnalysisRun run, AnalysisRun? previous, IBoundSourceCollector? collector = null)
    {
        _run = run;
        _collector = collector;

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
            syntax = SyntaxChecks.Analyze(root, text, cancellationToken)
                .Concat(ReviewChecks.Analyze(root, cancellationToken))
                .OrderBy(o => o.Start)
                .ToArray();
        }

        var supportsNamespaces = options.LanguageVersion >= LanguageVersion.CSharp10;
        var rules = RuleCatalog.Current.Active
            .Where(g => g.Scope is not ("razor" or "project" or "profile"))
            .Where(g => g.Scope != "semantic" || input.Model != null)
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

        if (input.Model != null)
        {
            _collector?.Collect(input, cancellationToken);
            var semantic = LinqCheck.Analyze(root, input.Model, cancellationToken)
                .Concat(SemanticChecks.Analyze(root, input.Model, cancellationToken));

            foreach (var observation in semantic)
            {
                AddFinding(input, observation, text, cancellationToken);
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

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(config + hash)));
    }

    private void AddFinding(
        SourceInput input,
        Observation observation,
        SourceText text,
        CancellationToken cancellationToken)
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
            Kind = conflict != null || group.ReviewOnly || group.Classification == "S" ? "review" : "violation",
            Project = input.Project?.Name ?? "",
            ProjectPath = input.Project?.Path,
            Framework = input.Project?.Framework,
            File = input.Root.SyntaxTree.FilePath,
            Line = position.Line + 1,
            Column = position.Character + 1,
            Length = observation.Length,
            Symbol = symbol,
            Message = check.Message,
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
    string? RootNamespace = null);

internal interface IBoundSourceCollector
{
    void Collect(SourceInput input, CancellationToken cancellationToken);
}
