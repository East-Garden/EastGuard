using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

internal static class NestedCallContracts
{
    private const string Matcher = "M:FakeItEasy.ArgumentConstraintManagerExtensions.Matches``1(" +
        "FakeItEasy.IArgumentConstraintManager{``0},System.Linq.Expressions.Expression{System.Func{``0,System.Boolean}})";

    private static readonly byte[] RuntimeToken = [0xb0, 0x3f, 0x5f, 0x7f, 0x11, 0xd5, 0x0a, 0x3a];
    private static readonly byte[] CoreToken = [0x7c, 0xec, 0x85, 0xd7, 0xbe, 0xa7, 0x79, 0x8e];
    private static readonly byte[] FrameworkToken = [0xb7, 0x7a, 0x5c, 0x56, 0x19, 0x34, 0xe0, 0x89];
    private static readonly byte[] NetStandardToken = [0xcc, 0x7b, 0x13, 0xff, 0xcd, 0x2d, 0xdd, 0x51];
    private static readonly byte[] XunitToken = [0x8d, 0x05, 0xb1, 0xbb, 0x7a, 0x6f, 0xdb, 0x6c];
    private static readonly byte[] FakeItEasyToken = [0xef, 0xf2, 0x8e, 0x21, 0x46, 0xd5, 0xfd, 0x2c];

    public static bool IsSimpleValue(IMethodSymbol method, IMethodSymbol outer)
    {
        if (method.Name is not ("Single" or "IsType" or "IsAssignableFrom" or "GetCalls"))
        {
            return IsRuntime(method.ContainingAssembly.Identity) && (IsFactory(method) || IsConversion(method));
        }

        if (!IsAssertion(outer))
        {
            return false;
        }

        if (IsXunit(method))
        {
            return method.GetDocumentationCommentId() is
                "M:Xunit.Assert.Single``1(System.Collections.Generic.IEnumerable{``0})" or
                "M:Xunit.Assert.Single(System.Collections.IEnumerable)" or
                "M:Xunit.Assert.IsType``1(System.Object)" or
                "M:Xunit.Assert.IsAssignableFrom``1(System.Object)";
        }

        return IsFakeItEasy(method) && method.GetDocumentationCommentId() == "M:FakeItEasy.Fake.GetCalls(System.Object)";
    }

    public static bool IsMatcher(
        IMethodSymbol method,
        InvocationExpressionSyntax call,
        SyntaxNode outer,
        SemanticModel model,
        CancellationToken token)
    {
        if (method.Name != "Matches" || !IsFakeItEasy(method) || method.GetDocumentationCommentId() != Matcher ||
            call.Expression is not MemberAccessExpressionSyntax { Expression: { } receiver } ||
            model.GetSymbolInfo(receiver, token).Symbol is not IPropertySymbol property ||
            property.OriginalDefinition.GetDocumentationCommentId() != "P:FakeItEasy.A`1.That" ||
            !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, property.ContainingAssembly))
        {
            return false;
        }

        if (outer is not InvocationExpressionSyntax ||
            outer.Parent is not LambdaExpressionSyntax { Parent: ArgumentSyntax argument } ||
            argument.Parent?.Parent is not InvocationExpressionSyntax setup ||
            model.GetSymbolInfo(setup, token).Symbol is not IMethodSymbol target ||
            !SymbolEqualityComparer.Default.Equals(method.ContainingAssembly, target.ContainingAssembly))
        {
            return false;
        }

        return target.OriginalDefinition.GetDocumentationCommentId() is
            "M:FakeItEasy.A.CallTo(System.Linq.Expressions.Expression{System.Action})" or
            "M:FakeItEasy.A.CallTo``1(System.Linq.Expressions.Expression{System.Func{``0}})";
    }

    public static bool IsRuntime(AssemblyIdentity identity)
    {
        return identity.Name switch
        {
            "System.Runtime" => identity.PublicKeyToken.SequenceEqual(RuntimeToken),
            "System.Private.CoreLib" => identity.PublicKeyToken.SequenceEqual(CoreToken),
            "mscorlib" => identity.PublicKeyToken.SequenceEqual(FrameworkToken),
            "netstandard" => identity.PublicKeyToken.SequenceEqual(NetStandardToken),
            _ => false
        };
    }

    private static bool IsFactory(IMethodSymbol method)
    {
        if (!method.IsStatic || method.Parameters.Length != 1 || method.Arity != 0 ||
            method.Parameters[0].RefKind != RefKind.None ||
            !SymbolEqualityComparer.Default.Equals(method.ReturnType, method.ContainingType))
        {
            return false;
        }

        var parameter = method.Parameters[0].Type.SpecialType;

        return method.ContainingType.ToDisplayString() switch
        {
            "System.TimeSpan" => method.Name switch
            {
                "FromDays" or "FromHours" => parameter is SpecialType.System_Int32 or SpecialType.System_Double,
                "FromMinutes" or "FromSeconds" or "FromMilliseconds" or "FromMicroseconds" =>
                    parameter is SpecialType.System_Int64 or SpecialType.System_Double,
                "FromTicks" => parameter == SpecialType.System_Int64,
                _ => false
            },
            "System.DateOnly" or "System.TimeOnly" =>
                method.Name == "FromDateTime" && parameter == SpecialType.System_DateTime,
            "System.DateTimeOffset" => method.Name is "FromUnixTimeSeconds" or "FromUnixTimeMilliseconds" &&
                parameter == SpecialType.System_Int64,
            _ => false
        };
    }

    private static bool IsConversion(IMethodSymbol method)
    {
        if (method is not { IsStatic: false, Name: "ToString", Parameters.Length: 0, Arity: 0 })
        {
            return false;
        }

        return method.ContainingType.SpecialType is
            SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_Byte or SpecialType.System_SByte or
            SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32 or
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double or
            SpecialType.System_Decimal || method.ContainingType.ToDisplayString() == "System.Guid";
    }

    private static bool IsAssertion(IMethodSymbol method)
    {
        if (!IsXunit(method))
        {
            return false;
        }

        return method.GetDocumentationCommentId() is
            "M:Xunit.Assert.Equal(System.String,System.String)" or
            "M:Xunit.Assert.Equal``1(``0,``0)" or
            "M:Xunit.Assert.Equal``1(System.Collections.Generic.IEnumerable{``0}," +
                "System.Collections.Generic.IEnumerable{``0})" or
            "M:Xunit.Assert.Empty(System.Collections.IEnumerable)" or
            "M:Xunit.Assert.NotEmpty(System.Collections.IEnumerable)" or
            "M:Xunit.Assert.Same(System.Object,System.Object)" or
            "M:Xunit.Assert.NotSame(System.Object,System.Object)" or
            "M:Xunit.Assert.True(System.Boolean)" or
            "M:Xunit.Assert.False(System.Boolean)" or
            "M:Xunit.Assert.Null(System.Object)" or
            "M:Xunit.Assert.NotNull(System.Object)" or
            "M:Xunit.Assert.Single``1(System.Collections.Generic.IEnumerable{``0})" or
            "M:Xunit.Assert.Single(System.Collections.IEnumerable)";
    }

    private static bool IsXunit(IMethodSymbol method)
    {
        var identity = method.ContainingAssembly.Identity;

        return identity.Name == "xunit.assert" && identity.PublicKeyToken.SequenceEqual(XunitToken) &&
            method.ContainingType.ToDisplayString() == "Xunit.Assert";
    }

    private static bool IsFakeItEasy(IMethodSymbol method)
    {
        var identity = method.ContainingAssembly.Identity;

        return identity.Name == "FakeItEasy" &&
            identity.PublicKeyToken.SequenceEqual(FakeItEasyToken);
    }
}
