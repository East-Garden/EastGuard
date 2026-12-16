using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming.Tests.Corpus;

public sealed class FixtureTests
{
    private static readonly string Root = GetFixtureDirectory();

    [Fact]
    public void Demo_CompilesAndMapsExactlyOnceToKey()
    {
        var trees = Directory.GetFiles(Path.Combine(Root, "Demo"), "*.cs", SearchOption.AllDirectories)
            .Select(path => CSharpSyntaxTree.ParseText(
                File.ReadAllText(path).ReplaceLineEndings("\n"),
                path: Path.GetFileName(path)))
            .ToArray();
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = Directory.GetFiles(runtime, "*.dll")
            .Where(file => Path.GetFileName(file) is "System.Private.CoreLib.dll" or "System.Runtime.dll" or
                "System.Linq.dll" or "System.Collections.dll" or "System.Private.Uri.dll" or
                "System.Text.Encoding.Extensions.dll" or "System.Net.Primitives.dll")
            .Select(file => MetadataReference.CreateFromFile(file));
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable);
        var compilation = CSharpCompilation.Create("Demo", trees, references, options);
        var errors = compilation.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.Empty(errors);

        var key = ReadAnswers().ToDictionary(a => (a.File, a.Start));
        var bodies = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var tree in trees)
        {
            var methods = tree.GetRoot()
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .Where(m => m.Body != null || m.ExpressionBody != null);

            foreach (var method in methods)
            {
                var location = (tree.FilePath, method.Identifier.SpanStart);
                Assert.True(key.Remove(location, out var answer), $"Missing method {location}.");
                var type = Assert.IsType<ClassDeclarationSyntax>(method.Parent);
                Assert.Equal(OpaqueId(type.Identifier.ValueText), answer.Family);
                Assert.Equal(OpaqueId($"{answer.File}@{answer.Start}"), answer.Id);

                var body = (SyntaxNode?)method.Body ?? method.ExpressionBody!.Expression;
                var text = body.ToString();
                Assert.NotEmpty(answer.Evidence);
                Assert.All(answer.Evidence, keyword => Assert.Contains(keyword, text, StringComparison.Ordinal));
                Assert.False(string.IsNullOrWhiteSpace(answer.Rationale));

                var tokens = string.Join(" ", body.DescendantTokens().Select(token => token.Text));

                if (!bodies.TryAdd(tokens, answer.Family))
                {
                    Assert.Equal(bodies[tokens], answer.Family);
                }
            }
        }

        Assert.Empty(key);
    }

    [Fact]
    public void Key_IsolatesFamiliesAndCoversEveryPartition()
    {
        var answers = ReadAnswers();
        Assert.InRange(answers.Length, 300, 500);
        Assert.Distinct(answers.Select(a => a.Id));
        Assert.All(answers.GroupBy(a => a.Family), family => Assert.Single(family.Select(a => a.Split).Distinct()));
        Assert.All(answers, a => Assert.Equal(a.Expected == Label.Uncertain, a.Ambiguous));

        var smoke = answers.Where(a => a.Smoke).ToArray();
        Assert.Equal(24, smoke.Length);
        Assert.All(smoke, a => Assert.Equal("development", a.Split));
        Assert.All(smoke.GroupBy(a => a.Family), family =>
        {
            Assert.Contains(family, a => a.Expected == Label.Clear);
            Assert.Contains(family, a => a.Expected is Label.Contradiction or Label.Write or Label.Vague);
        });

        var splits = answers.ToLookup(a => a.Split);
        Assert.Equal(4, splits.Count);

        foreach (var split in new[] { "development", "calibration", "test", "noise" })
        {
            var counts = splits[split].ToLookup(a => a.Expected);

            foreach (var label in Enum.GetValues<Label>())
            {
                var minimum = split == "test" && label != Label.Uncertain ? 20 : 1;
                Assert.True(counts[label].Count() >= minimum, $"{split} needs {minimum} {label} cases.");
            }
        }

        var noise = splits["noise"].Where(a => !a.Ambiguous).ToArray();
        Assert.True(noise.Count(a => a.Expected == Label.Clear) >= noise.Length * 0.9);
        Assert.Contains(answers, a => a.Expected == Label.Write && a.Secondary.Contains(Label.Contradiction));
    }

    [Fact]
    public void ProviderInput_UsesOnlyOpaqueIdentitySignatureAndFacts()
    {
        var input = new MethodInput("0123456789abcdef", "test", "Read", "Gauge", [], "int",
            [new Fact("op1", OperationKind.Return, "Value", "Gauge")]);
        var json = JsonSerializer.SerializeToElement(input);
        var names = json.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal);

        Assert.Equal(["CaseId", "ContainingType", "Name", "Operations", "ParameterTypes", "ResultType", "Schema",
            "Split", "Truncated"], names);
        var fact = json.GetProperty("Operations")[0];
        Assert.Equal(["Id", "IsSelf", "Kind", "Receiver", "Target"],
            fact.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
    }

    private static Answer[] ReadAnswers()
    {
        var options = new JsonSerializerOptions
        {
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true
        };

        return JsonSerializer.Deserialize<Answer[]>(File.ReadAllText(Path.Combine(Root, "key.json")), options)!;
    }

    private static string OpaqueId(string identity)
    {
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes($"20261216|{identity}"));

        return Convert.ToHexStringLower(digest.AsSpan(0, 8));
    }

    private static string GetFixtureDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, "experiments", "fixtures", "naming");

            if (Directory.Exists(path))
            {
                return path;
            }
        }

        throw new DirectoryNotFoundException("Run the corpus validator inside the EastGuard checkout.");
    }
}
