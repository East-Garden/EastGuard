using EastGuard.Naming.Roslyn;

namespace EastGuard.Naming;

internal static class Explanations
{
    public static string Rule(Label label) => label switch
    {
        Label.Contradiction => "EXP-NAM-001",
        Label.Write => "EXP-NAM-002",
        Label.Vague => "EXP-NAM-003",
        _ => throw new InvalidDataException("Only a supported review has a rule.")
    };

    public static Review Resolve(LocalMethod method, Prediction result)
    {
        var input = method.Input;
        var supported = RoslynClassifier.Support(method, result.Label);

        if (supported.IsEmpty || !supported.SequenceEqual(result.EvidenceIds))
        {
            throw new InvalidDataException("Classifier cited facts that cannot support its review.");
        }

        var operations = result.EvidenceIds.Select(id => input.Operations.Single(f => f.Id == id));
        var details = operations.Select(f => f.Kind switch
        {
            OperationKind.Call => $"calls {f.Target}",
            OperationKind.Return => $"returns the result of {f.Target}",
            _ => $"writes to {f.Target}"
        });
        var question = result.Label switch
        {
            Label.Write => "Should this query change state?",
            Label.Contradiction => "Does the result match the name?",
            _ => "Does the name convey this operation?"
        };
        var description = method.Refinement?.Description ?? string.Join(" and ", details.Distinct());
        var reason = $"{input.ContainingType}.{input.Name} {description}. {question}";

        return new Review(method.Project, method.Framework, method.File, method.Symbol, method.Identifier,
            Rule(result.Label), reason, [.. supported.Select(id => method.Evidence[id])]);
    }
}
