using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Analysis.Rules;

public static partial class NamingChecks
{
    private static bool IsGeneric(string[] words) =>
        words.FirstOrDefault() is "process" or "do" or "handle" or "execute" or "run" or "perform" or "manage" or
            "apply" or "compute" or "calculate" or "work" or "action" or "transform" or "operate" &&
        words.Skip(1)
            .All(w => w is "data" or "work" or "stuff" or "thing" or "things" or "it" or "this" or
                "task" or "item" or "items" or "value" or "values" or "info" or "action" or "something" or "operation");

    private static Evidence? Vague(BoundMethod scope, string[] words)
    {
        var generic = IsGeneric(words);
        var role = Split(scope.Owner).LastOrDefault();
        var namedRole = role is "handler" or "processor" or "calculator" or
            "command" or "job" or "worker" or "callback";

        if (generic && !(words.Length == 1 && namedRole) && scope.Behavior is { } behavior)
        {
            // Work may be the physical quantity calculated by a scalar expression.
            if (words.Length == 2 && words[0] is "calculate" or "compute" && words[1] == "work" && scope.OnlyResult &&
                scope.Returns[0] is IBinaryOperation { OperatorMethod: null,
                    Type.SpecialType: >= SpecialType.System_SByte and <= SpecialType.System_Double })
            {
                return null;
            }

            return behavior;
        }

        if (scope.Returns.Count != 1 || scope.MayChangeInputs || namedRole ||
            role is "pipeline" or "adapter" or "middleware")
        {
            return null;
        }

        var result = scope.Returns[0];

        if (generic)
        {
            if (result is IPropertyReferenceOperation
                {
                    Property.Name: "Length", Property.ContainingType.SpecialType: SpecialType.System_Array,
                    Instance: IMemberReferenceOperation
                        { Type: IArrayTypeSymbol, Instance: IParameterReferenceOperation } items
                })
            {
                var target = Target(items.Member);

                if (!Incidental(target))
                {
                    return new Evidence($"returns the length of {items.Member.Name}", result);
                }
            }

            if (result is IFlowCaptureReferenceOperation &&
                scope.Original(result) is IConditionalOperation conditional && IsFloor(conditional))
            {
                return new Evidence("returns the greater of two arguments", result);
            }
        }

        if (words.Length != 2 || words[0] != "process" || result is not IInvocationOperation call)
        {
            return null;
        }

        if (words[1] == "input" &&
            call.Instance is IParameterReferenceOperation && Target(call) == "string.Replace" &&
            call.Arguments.Length == 2 &&
            call.Arguments[0].Value.ConstantValue is { HasValue: true, Value: char or string { Length: > 0 } } &&
            call.Arguments[1].Value.ConstantValue.HasValue &&
            !Equals(call.Arguments[0].Value.ConstantValue.Value, call.Arguments[1].Value.ConstantValue.Value))
        {
            return new Evidence("returns the result of string.Replace", call);
        }

        if (words[1] == "list")
        {
            var filter = Target(call) == "System.Linq.Enumerable.ToArray" && call.Arguments.Length == 1 &&
                Unwrap(call.Arguments[0].Value) is IInvocationOperation inner ? inner : call;

            if (Target(filter) == "System.Linq.Enumerable.Where" && filter.Arguments.Length == 2 &&
                IsParameter(filter.Arguments[0].Value) && Selector(scope, filter.Arguments[1].Value) is
                    { Parameter: var item, Result: var predicate } &&
                !predicate.ConstantValue.HasValue && predicate.DescendantsAndSelf()
                    .OfType<IParameterReferenceOperation>()
                    .Any(p => Same(p.Parameter, item)))
            {
                return new Evidence("filters the input with Enumerable.Where", filter);
            }
        }

        return null;
    }

    private static bool IsFloor(IConditionalOperation op) =>
        op.Condition is IBinaryOperation
        {
            OperatorKind: BinaryOperatorKind.LessThan, OperatorMethod: null, IsLifted: false,
            LeftOperand: IParameterReferenceOperation left, RightOperand: IParameterReferenceOperation right
        } && left.Type?.SpecialType is
            SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Decimal &&
        left.Parameter.RefKind == RefKind.None && right.Parameter.RefKind == RefKind.None &&
        op.WhenTrue is IParameterReferenceOperation floor && op.WhenFalse is IParameterReferenceOperation original &&
        !Same(left.Parameter, right.Parameter) && Same(left.Parameter, original.Parameter) &&
        Same(right.Parameter, floor.Parameter);
}
