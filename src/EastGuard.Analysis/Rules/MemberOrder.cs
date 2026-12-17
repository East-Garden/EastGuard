using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

internal static class MemberOrder
{
    public static int Rank(MemberDeclarationSyntax member)
    {
        return member switch
        {
            FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.ConstKeyword) => 1,
            FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.StaticKeyword) => 2,
            FieldDeclarationSyntax f when f.Modifiers.Any(SyntaxKind.PrivateKeyword) => 3,
            ConstructorDeclarationSyntax => 4,
            PropertyDeclarationSyntax => 5,
            MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.PublicKeyword) => 6,
            MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.InternalKeyword) => 7,
            MethodDeclarationSyntax m when m.Modifiers.Any(SyntaxKind.PrivateKeyword) => 8,
            BaseTypeDeclarationSyntax => 9,
            _ => 0
        };
    }
}
