using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Naming.Roslyn;

// Keep Roslyn objects inside extraction. Only the local runner holds the normalized match and spans.
internal static partial class BoundPatterns
{
    private sealed record Match(Change Change, Label Label, string Description, params IOperation[] Evidence);

    internal static LocalMethod Extract(LocalMethod method, string owner, SemanticModel model,
        ControlFlowGraph graph, SourceText text, Change changes, CancellationToken token)
    {
        var input = method.Input;
        var baseline = RoslynClassifier.Predict(input).Label;

        if (baseline == Label.Write)
        {
            return method;
        }

        var words = RoslynClassifier.Split(input.Name);
        var reachable = graph.Blocks.Where(b => b.IsReachable).ToArray();
        var returns = reachable.Where(b => b.FallThroughSuccessor?.Semantics == ControlFlowBranchSemantics.Return)
            .Select(b => b.BranchValue!).ToArray();

        if (returns.Length == 0 || returns.Length > 24)
        {
            return method;
        }

        var type = RoslynClassifier.Split(owner);
        var match = Mutation(input, words, type, reachable, returns, model, changes, token);

        if (match == null && baseline != Label.Contradiction)
        {
            match = Contradiction(input, words, reachable, returns, model, changes, token)
                ?? Vague(input, words, type, reachable, returns, model, changes, baseline, token);
        }

        if (match == null || match.Evidence.Length > 24)
        {
            return method;
        }

        var locations = method.Evidence.ToBuilder();
        var ids = ImmutableArray.CreateBuilder<string>();

        foreach (var operation in match.Evidence)
        {
            var id = $"local{ids.Count + 1}";
            locations.Add(id, MethodExtractor.Locate(text, operation.Syntax.Span));
            ids.Add(id);
        }

        return method with
        {
            Evidence = locations.ToImmutable(),
            Refinement = new Refinement(match.Change, match.Label, match.Description, ids.ToImmutable())
        };
    }

    private static bool Same(ISymbol? left, ISymbol? right) =>
        left != null && SymbolEqualityComparer.Default.Equals(left, right);

    private static IOperation Unwrap(IOperation op)
    {
        while (op is IConversionOperation { IsImplicit: true, OperatorMethod: null } conversion)
        {
            op = conversion.Operand;
        }

        return op;
    }

    private static bool Parameter(IOperation operation)
    {
        var value = Unwrap(operation);

        return value is IParameterReferenceOperation { Parameter.RefKind: RefKind.None } &&
            (Same(value.Type, operation.Type) || value.Type?.IsReferenceType == true && operation.Type?.IsReferenceType == true);
    }

    private static bool Enabled(Change changes, Change item) => (changes & item) != 0;

    private static bool MayInvokeCapture(IOperation op) => op is IInvocationOperation
        { TargetMethod.MethodKind: MethodKind.LocalFunction or MethodKind.DelegateInvoke };
}
