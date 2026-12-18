using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace EastGuard.Analysis.Rules;

public static partial class ReviewChecks
{
    private static void CheckContracts(SyntaxNode node, List<Observation> results)
    {
        switch (node)
        {
            case MethodDeclarationSyntax m:
                if (m.ParameterList.Parameters.Count >= 4)
                {
                    Add(results, "EG0121", m.Identifier);
                }

                if (m.ParameterList.Parameters.Any(p => IsBool(p.Type) && m.DescendantNodes().OfType<IfStatementSyntax>()
                    .Any(i => Name(i.Condition) == p.Identifier.ValueText)))
                {
                    Add(results, "EG0167", m.Identifier);
                }

                if (PublicContract(m) && m.ReturnType.DescendantNodesAndSelf().OfType<TupleTypeSyntax>()
                    .Any())
                {
                    Add(results, "EG0333", m.Identifier);
                }

                if (!m.Identifier.ValueText.StartsWith("Try", StringComparison.Ordinal) &&
                    m.ParameterList.Parameters.Any(p => p.Modifiers.Any(SyntaxKind.OutKeyword)))
                {
                    Add(results, "EG0334", m.Identifier);
                }

                if (m.ParameterList.Parameters.FirstOrDefault()?.Modifiers.Any(SyntaxKind.ThisKeyword) == true)
                {
                    Add(results, "EG0335", m.Identifier);
                }

                if ((m.Modifiers.Any(SyntaxKind.PrivateKeyword) || InType(m, "Repository")) &&
                    m.ParameterList.Parameters.Any(p => Name(p.Type) == "CancellationToken" && p.Default != null))
                {
                    Add(results, "EG0188", m.Identifier);
                }

                if (m.DescendantNodes().Any(n => n is WhileStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax) &&
                    m.ParameterList.Parameters.Any(p => Name(p.Type) == "CancellationToken" &&
                    !m.DescendantNodes().OfType<IdentifierNameSyntax>()
                        .Any(n => Name(n) == p.Identifier.ValueText)))
                {
                    Add(results, "EG0190", m.Identifier);
                }

                var returnType = Unwrap(m.ReturnType);
                var returnName = Name(returnType);

                if (returnType is NullableTypeSyntax nullable && Collection(nullable.ElementType))
                {
                    Add(results, "EG0185", m.Identifier);
                }

                if (Calls(m).Count(IsSave) > 1)
                {
                    Add(results, "EG0110", m.Identifier);
                }

                if (InType(m, "Repository") && Calls(m).Any(c => Name(c) is "Add" or "Update" or "Remove" or "AddAsync") &&
                    !Calls(m).Any(IsSave))
                {
                    Add(results, "EG0112", m.Identifier);
                }

                if (InType(m, "Repository") && m.DescendantNodes().OfType<AssignmentExpressionSyntax>()
                    .Any(a => Name(a.Left) == "IsModified"))
                {
                    Add(results, "EG0113", m.Identifier);
                }

                if (InType(m, "Repository") && m.Identifier.ValueText.StartsWith("Get", StringComparison.Ordinal) &&
                    returnType is NullableTypeSyntax)
                {
                    Add(results, "EG0115", m.Identifier);
                }

                if (InType(m, "Repository") && m.Identifier.ValueText is "Get" or "Find" &&
                    m.ParameterList.Parameters.Any(p => p.Identifier.ValueText == "id"))
                {
                    Add(results, "EG0116", m.Identifier);
                }

                if (InType(m, "Repository") && PublicContract(m) && returnName == "List")
                {
                    Add(results, "EG0146", m.Identifier);
                }

                if (m.Body?.Statements.OfType<IfStatementSyntax>()
                    .Count(i => i.Statement is ThrowStatementSyntax) > 1)
                {
                    Add(results, "EG0179", m.Identifier);
                }

                if (m.Parent is ClassDeclarationSyntax && PublicContract(m) && Documentation(m).Contains("<summary"))
                {
                    Add(results, "EG0308", m.Identifier);
                }

                if (PublicContract(m) && m.DescendantNodes().OfType<ThrowStatementSyntax>()
                    .Any(t => t.Expression != null) &&
                    !Documentation(m).Contains("<exception"))
                {
                    Add(results, "EG0309", m.Identifier);
                }

                if (InType(m, "Client") && m.Identifier.ValueText == "SendAsync")
                {
                    Add(results, "EG0171", m.Identifier);
                }

                if (InType(m, "Repository") && m.Identifier.ValueText.StartsWith("Update", StringComparison.Ordinal) &&
                    m.ParameterList.Parameters.Any(p => Name(p.Type).EndsWith("Entity", StringComparison.Ordinal)))
                {
                    Add(results, "EG0199", m.Identifier);
                }

                if (InType(m, "Controller") && returnName.EndsWith("Dto", StringComparison.Ordinal) &&
                    m.ParameterList.Parameters.Any(p => Name(p.Type) == returnName))
                {
                    Add(results, "EG0215", m.Identifier);
                }

                if (InType(m, "Controller") && returnName is "ActionResult" or "IActionResult")
                {
                    Add(results, "EG0217", m.Identifier);
                }

                break;
            case PropertyDeclarationSyntax p:
                if (new[] { "ID", "API", "URL", "PDF" }.Any(a => p.Identifier.ValueText.EndsWith(a, StringComparison.Ordinal)))
                {
                    Add(results, "EG0129", p.Identifier);
                }

                if (InType(p, "Model") && !InType(p, "ViewModel") && !InType(p, "FormModel") &&
                    p.Modifiers.Any(SyntaxKind.PublicKeyword) && Mutable(p))
                {
                    Add(results, "EG0106", p.Identifier);
                }

                if (InType(p, "Entity") && p.ExpressionBody != null)
                {
                    Add(results, "EG0108", p.Identifier);
                }

                if (InType(p, "ValueObject") && Mutable(p))
                {
                    Add(results, "EG0150", p.Identifier);
                }

                if (InType(p, "Model") && p.Identifier.ValueText.EndsWith("Id", StringComparison.Ordinal) &&
                    (p.Type is PredefinedTypeSyntax || Name(p.Type) == "Guid"))
                {
                    Add(results, "EG0151", p.Identifier);
                }

                if (HasAttribute(p, "Required") && !p.Modifiers.Any(SyntaxKind.RequiredKeyword) && p.Initializer == null)
                {
                    Add(results, "EG0154", p.Identifier);
                }

                if ((InType(p, "Request") || InType(p, "Response")) && Name(p.Type).EndsWith("Entity", StringComparison.Ordinal))
                {
                    Add(results, "EG0157", p.Identifier);
                }

                if (InType(p, "ViewModel") && p.Modifiers.Any(SyntaxKind.StaticKeyword) && Mutable(p))
                {
                    Add(results, "EG0230", p.Identifier);
                }

                break;
            case DefaultExpressionSyntax value:
                if (Name(value.Type).EndsWith("Id", StringComparison.Ordinal))
                {
                    Add(results, "EG0155", value.GetFirstToken());
                }

                break;
            case VariableDeclaratorSyntax variable:
                var fieldName = variable.Identifier.ValueText;

                if (variable.Identifier.ValueText.TrimStart('_') is "ct" or "db" or "ctx" or "repo" or "ex")
                {
                    Add(results, "EG0124", variable.Identifier);
                }

                if (variable.Parent?.Parent is FieldDeclarationSyntax field && field.Modifiers.Any(SyntaxKind.PrivateKeyword) &&
                    !field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword) &&
                    !(fieldName.Length > 1 && fieldName[0] == '_' && fieldName[1] is >= 'a' and <= 'z'))
                {
                    Add(results, "EG0128", variable.Identifier);
                }

                break;
            case InterfaceDeclarationSyntax iface:
                if (iface.Identifier.ValueText.EndsWith("ReadRepository", StringComparison.Ordinal) ||
                    iface.Identifier.ValueText.EndsWith("WriteRepository", StringComparison.Ordinal))
                {
                    Add(results, "EG0159", iface.GetFirstToken());
                }

                break;
            case TypeDeclarationSyntax t:
                if (t.Identifier.ValueText == "BusinessException" && (!t.Modifiers.Any(SyntaxKind.AbstractKeyword) ||
                    t.Members.OfType<PropertyDeclarationSyntax>()
                        .Any()) || t.Identifier.ValueText == "NotFoundException" &&
                    Name(t.BaseList?.Types.FirstOrDefault()?.Type) != "Exception")
                {
                    Add(results, "EG0180", t.Identifier);
                }

                if (t.Parent is TypeDeclarationSyntax && (t.Modifiers.Any(SyntaxKind.PublicKeyword) ||
                    t.Modifiers.Any(SyntaxKind.InternalKeyword) || t.Members.OfType<MethodDeclarationSyntax>()
                        .Any()))
                {
                    Add(results, "EG0338", t.Identifier);
                }

                if (t is ClassDeclarationSyntax && t.Identifier.ValueText.EndsWith("Service", StringComparison.Ordinal) &&
                    t.BaseList == null && !t.Modifiers.Any(SyntaxKind.StaticKeyword))
                {
                    Add(results, "EG0158", t.Identifier);
                }

                if (t is ClassDeclarationSyntax && t.Identifier.ValueText.EndsWith("Service", StringComparison.Ordinal) &&
                    t.Modifiers.Any(SyntaxKind.PublicKeyword) && t.BaseList != null)
                {
                    Add(results, "EG0164", t.Identifier);
                }

                if (t.BaseList?.Types.Any(b => Name(b.Type).EndsWith("Base", StringComparison.Ordinal)) == true)
                {
                    Add(results, "EG0172", t.Identifier);
                }

                if (t.Identifier.ValueText.EndsWith("Base", StringComparison.Ordinal) &&
                    t.Members.OfType<MethodDeclarationSyntax>()
                        .Any(m => m.ExpressionBody?.Expression is InvocationExpressionSyntax))
                {
                    Add(results, "EG0169", t.Identifier);
                }

                if (t.Members.OfType<PropertyDeclarationSyntax>()
                    .Count(p => IsBool(p.Type) && HasAttribute(p, "Parameter")) > 1)
                {
                    Add(results, "EG0253", t.Identifier);
                }

                if (t.Identifier.ValueText.EndsWith("ViewModel", StringComparison.Ordinal) &&
                    t.Members.OfType<PropertyDeclarationSyntax>()
                        .Count(p => IsBool(p.Type) &&
                    p.Identifier.ValueText.StartsWith("Is", StringComparison.Ordinal)) > 1)
                {
                    Add(results, "EG0232", t.Identifier);
                }

                break;
        }
    }

    private static bool IsSave(InvocationExpressionSyntax c)
    {
        return Name(c) is "SaveChanges" or "SaveChangesAsync";
    }

    private static bool Mutable(PropertyDeclarationSyntax p)
    {
        return p.AccessorList?.Accessors.Any(a => a.IsKind(SyntaxKind.SetAccessorDeclaration) && a.Modifiers.Count == 0) == true;
    }

    private static bool IsBool(TypeSyntax? type)
    {
        return type is PredefinedTypeSyntax p && p.Keyword.IsKind(SyntaxKind.BoolKeyword);
    }

    private static bool PublicContract(MethodDeclarationSyntax m)
    {
        return m.Parent is InterfaceDeclarationSyntax || m.Modifiers.Any(SyntaxKind.PublicKeyword);
    }

    private static TypeSyntax Unwrap(TypeSyntax type)
    {
        return type is GenericNameSyntax generic && Name(type) is "Task" or "ValueTask"
            ? generic.TypeArgumentList.Arguments[0]
            : type;
    }

    private static bool Collection(TypeSyntax type)
    {
        return type is ArrayTypeSyntax || Name(type) is "List" or "IEnumerable" or "IReadOnlyList" or "ICollection";
    }

    private static string Documentation(MethodDeclarationSyntax m)
    {
        return string.Concat(m.GetLeadingTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)));
    }
}
