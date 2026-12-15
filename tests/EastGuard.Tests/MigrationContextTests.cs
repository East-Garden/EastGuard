using EastGuard.Analysis.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace EastGuard.Tests;

public sealed class MigrationContextTests
{
    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore.Relational", "Change.Designer.cs", "Change", true)]
    [InlineData("Microsoft.EntityFrameworkCore.Relational", "Other.Designer.cs", "Change", false)]
    [InlineData("Microsoft.EntityFrameworkCore.Relational", "Change.Designer.cs", "Other", false)]
    [InlineData("Custom", "Change.Designer.cs", "Change", false)]
    public void HasDesigner_PairedPartialType_RequiresMatchingBaseTypeAndFile(
        string library,
        string path,
        string partialName,
        bool expected)
    {
        var runtime = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
        var stub = CSharpSyntaxTree.ParseText("""
            namespace Microsoft.EntityFrameworkCore.Migrations;
            public abstract class Migration { }
            """);
        var dependency = CSharpCompilation.Create(library, [stub], [runtime], options);
        var source = CSharpSyntaxTree.ParseText("""
            using Microsoft.EntityFrameworkCore.Migrations;
            namespace Examples { public partial class Change : Migration { } }
            """, path: "Change.cs");
        var designer = CSharpSyntaxTree.ParseText($"namespace Examples; partial class {partialName} {{ }}", path: path);
        var compilation = CSharpCompilation.Create(
            "Example",
            [source, designer],
            [runtime, dependency.ToMetadataReference()],
            options);
        var model = compilation.GetSemanticModel(source);
        var root = source.GetCompilationUnitRoot();

        var paired = MigrationContext.HasDesigner(root, model, CancellationToken.None);

        Assert.Equal(expected, paired);
    }
}
