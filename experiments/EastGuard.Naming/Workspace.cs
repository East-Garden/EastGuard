using System.Diagnostics;
using EastGuard.Analysis.Rules;
using EastGuard.Cli;
using EastGuard.Cli.Runs;
using EastGuard.Cli.Scanning;
using EastGuard.Naming.Roslyn;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Naming;

internal sealed class Workspace(string target, string split, Suite? suite, Change changes = Change.None)
    : IBoundSourceCollector
{
    private readonly string _root = Path.GetDirectoryName(Path.GetFullPath(target))!;
    private readonly Stopwatch _extraction = new();
    private readonly HashSet<(string File, int Line, int Column)> _lookups = [];
    private readonly Dictionary<string, int> _skips = [];
    private readonly List<LocalMethod> _methods = [];
    private AnalysisRun? _run;

    public double ExtractionMs => _extraction.Elapsed.TotalMilliseconds;
    public Dictionary<string, int> Skips => _skips;
    public IReadOnlyList<LocalMethod> Methods => _methods;
    public bool HasLookupReview(LocalMethod method) =>
        _lookups.Contains((method.File, method.Identifier.Line, method.Identifier.Column));

    public async Task LoadAsync(bool baseline, CancellationToken token, bool compilerOnly = false)
    {
        var options = new Options("analyze", target) { Full = true, NoSave = true };
        _run = compilerOnly
            ? CompileFixtures(token)
            : await AnalysisRunner.AnalyzeAsync(options, null, null, null, token, baseline ? null : this);
        token.ThrowIfCancellationRequested();

        if (!_run.Complete)
        {
            throw new InvalidDataException("Workspace validation failed. " + string.Join(" ", _run.Issues.Take(4)));
        }

        _skips["generatedFiles"] = _run.Files.Count(f => f.Generated);
        _skips["migrationFiles"] = _run.Files.Count(f => f.ExcludedMigration);

        foreach (var finding in _run.Findings.Where(f => f.Rule == "DB-08"))
        {
            _lookups.Add((Relative(finding.File), finding.Line, finding.Column));
        }
    }

    public void Collect(SourceInput input, CancellationToken token)
    {
        _extraction.Start();
        var project = input.Project!;
        var file = Relative(input.Root.SyntaxTree.FilePath);

        if (suite != null && (!suite.Sources.TryGetValue(file, out var expected) ||
            input.Root.SyntaxTree.GetText(token).ToString() != expected || project.Path != suite.Project))
        {
            throw new InvalidDataException("Unexpected source or project in the synthetic suite.");
        }

        var collected = MethodExtractor.Extract(input.Model!, Relative(project.Path), project.Framework!,
            file, split, token, changes);
        _methods.AddRange(collected.Methods);

        foreach (var (reason, count) in collected.Skips)
        {
            _skips[reason] = _skips.GetValueOrDefault(reason) + count;
        }

        _extraction.Stop();
    }

    public void VerifyFresh()
    {
        if (_run == null || InputHash.GetStatus(_run) != "knownInputsOnly")
        {
            throw new InvalidDataException("Workspace inputs changed or became unreadable during scoring. Run again.");
        }
    }

    // Validate the identical, fixed demo without a build host in network-restricted environments.
    private AnalysisRun CompileFixtures(CancellationToken token)
    {
        var demo = suite ?? throw new InvalidOperationException("A verified synthetic demo is required.");
        var run = new AnalysisRun { Target = demo.Project, Scope = "fixtures" };
        var project = new Cli.Runs.ProjectInfo(demo.Project, "Demo", "net10.0", demo.Sources.Count);
        var scan = new SourceScan(run, null, this);
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = Directory.GetFiles(runtime, "*.dll")
            .Where(file => Path.GetFileName(file) is "System.Private.CoreLib.dll" or "System.Runtime.dll" or
                "System.Linq.dll" or "System.Collections.dll" or "System.Private.Uri.dll" or
                "System.Text.Encoding.Extensions.dll" or "System.Net.Primitives.dll")
            .Select(file => MetadataReference.CreateFromFile(file));
        var trees = demo.Sources.Select(entry => CSharpSyntaxTree.ParseText(entry.Value,
            path: Path.Combine(_root, entry.Key), cancellationToken: token)).ToArray();
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("Demo", trees, references, options);
        AnalysisRunner.RecordErrors(run, "Demo", compilation.GetDiagnostics(token));

        foreach (var tree in trees)
        {
            run.Inputs[tree.FilePath] = InputHash.Read(tree.FilePath);

            if (File.ReadAllText(tree.FilePath) != tree.GetText(token).ToString())
            {
                throw new InvalidDataException("A synthetic file changed before binding.");
            }

            var input = new SourceInput(tree.GetCompilationUnitRoot(token), project, new FileStyle(null, null, null),
                compilation.GetSemanticModel(tree));
            scan.Analyze(input, token);
        }

        return run;
    }

    private string Relative(string path) => Path.GetRelativePath(_root, path).Replace('\\', '/');
}
