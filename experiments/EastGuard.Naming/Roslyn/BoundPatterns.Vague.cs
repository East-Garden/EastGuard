using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Naming.Roslyn;

internal static partial class BoundPatterns
{
    private static Match? Vague(MethodInput input, string[] words, string[] type, BasicBlock[] blocks,
        IOperation[] returns, SemanticModel model, Change changes, Label baseline, CancellationToken token)
    {
        if (returns is not [var result])
        {
            return null;
        }

        if (baseline == Label.Vague && Enabled(changes, Change.V0) &&
            words is ["calculate" or "compute", "work"] && input.Operations is [{ Kind: OperationKind.Return }] &&
            result is IBinaryOperation { OperatorMethod: null, Type.SpecialType: >= SpecialType.System_SByte
                and <= SpecialType.System_Double })
        {
            return new Match(Change.V0, Label.Clear, "");
        }

        if (baseline != Label.Clear || ChangedInput(blocks) ||
            type.LastOrDefault() is "handler" or "processor" or "calculator" or
            "command" or "job" or "worker" or "callback" or "pipeline" or "adapter" or "middleware")
        {
            return null;
        }

        if (RoslynClassifier.IsGeneric(words))
        {
            if (Enabled(changes, Change.Length) && result is IPropertyReferenceOperation
                {
                    Property.Name: "Length", Property.ContainingType.SpecialType: SpecialType.System_Array,
                    Instance: IMemberReferenceOperation { Type: IArrayTypeSymbol, Instance: IParameterReferenceOperation } items
                } && !Incidental(items))
            {
                return new Match(Change.Length, Label.Vague, $"returns the length of {items.Member.Name}", result);
            }

            if (Enabled(changes, Change.LowerBound) && result is IFlowCaptureReferenceOperation &&
                model.GetOperation(result.Syntax, token) is IConditionalOperation conditional && IsFloor(conditional))
            {
                return new Match(Change.LowerBound, Label.Vague, "returns the greater of two arguments", result);
            }
        }

        if (result is not IInvocationOperation call)
        {
            return null;
        }

        if (Enabled(changes, Change.Replace) && words is ["process", "input"] &&
            call.Instance is IParameterReferenceOperation && Target(call) == "string.Replace" &&
            call.Arguments is [var oldValue, var newValue] &&
            oldValue.Value.ConstantValue is { HasValue: true, Value: char or string { Length: > 0 } } &&
            newValue.Value.ConstantValue.HasValue &&
            !Equals(oldValue.Value.ConstantValue.Value, newValue.Value.ConstantValue.Value))
        {
            return new Match(Change.Replace, Label.Vague, "returns the result of string.Replace", call);
        }

        if (Enabled(changes, Change.Filter) && words is ["process", "list"])
        {
            var filter = Target(call) == "System.Linq.Enumerable.ToArray" &&
                call.Arguments is [var first] && Unwrap(first.Value) is IInvocationOperation inner ? inner : call;

            if (Target(filter) == "System.Linq.Enumerable.Where" &&
                filter.Arguments is [var source, { Value: IDelegateCreationOperation
                    { Target: IFlowAnonymousFunctionOperation lambda } }] && Parameter(source.Value) &&
                model.GetOperation(lambda.Syntax, token) is IAnonymousFunctionOperation
                {
                    Symbol.Parameters: [var item],
                    Body.Operations: [IReturnOperation { ReturnedValue: { } predicate }]
                } && !predicate.ConstantValue.HasValue && predicate.DescendantsAndSelf()
                    .OfType<IParameterReferenceOperation>().Any(p => Same(p.Parameter, item)))
            {
                return new Match(Change.Filter, Label.Vague, "filters the input with Enumerable.Where", filter);
            }
        }

        return null;
    }

    private static bool IsFloor(IConditionalOperation op) =>
        op.Condition is IBinaryOperation
        {
            OperatorKind: BinaryOperatorKind.LessThan, OperatorMethod: null, IsLifted: false,
            LeftOperand: IParameterReferenceOperation left, RightOperand: IParameterReferenceOperation right
        } && left.Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Decimal
        && left.Parameter.RefKind == RefKind.None && right.Parameter.RefKind == RefKind.None &&
        op.WhenTrue is IParameterReferenceOperation floor && op.WhenFalse is IParameterReferenceOperation original &&
        !Same(left.Parameter, right.Parameter) && Same(left.Parameter, original.Parameter) &&
        Same(right.Parameter, floor.Parameter);
}
