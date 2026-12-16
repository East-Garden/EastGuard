using System.Text.Json;
using EastGuard.Naming.Providers.UniXcoder;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Naming.Tests;

public sealed class EncoderTests
{
    [Fact]
    public void MissingCosineCannotBecomeAZeroScore()
    {
        const string response = """{"id":"a","nameTokens":5,"bodyTokens":7}""";

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Similarity>(response, JsonSerializerOptions.Web));
    }

    [Fact]
    public void RemovesDeclarationRecursionCommentsAndValues()
    {
        var source = """
            string GetHTTPData(int n) => n > 1234 ? this.GetHTTPData(n - 1) : $"secret {n}"; // private
            """;
        var method = Assert.IsType<MethodDeclarationSyntax>(SyntaxFactory.ParseMemberDeclaration(source));
        var pair = Pair.Mask("x", method);

        Assert.Equal("get http data", pair.Name);
        Assert.DoesNotContain("GetHTTPData", pair.Body);
        Assert.DoesNotContain("secret", pair.Body);
        Assert.DoesNotContain("1234", pair.Body);
        Assert.DoesNotContain("private", pair.Body);
        Assert.Contains("self", pair.Body);
    }
}
