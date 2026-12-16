using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Naming.Roslyn;

internal static partial class BoundPatterns
{
    private static Match? Contradiction(MethodInput input, string[] words, BasicBlock[] blocks, IOperation[] returns,
        SemanticModel model, Change changes, CancellationToken token)
    {
        if (!Enabled(changes, Change.C1 | Change.C2 | Change.C3) || words.Length == 0)
        {
            return null;
        }

        // Every reachable return must establish the same contradiction.
        Match? first = null;
        var evidence = new List<IOperation>();

        foreach (var result in returns)
        {
            token.ThrowIfCancellationRequested();
            var match = result switch
            {
                IInvocationOperation call => OppositeCall(call, words, model, token),
                IBinaryOperation binary when input.ParameterTypes.Length == 1 => Numeric(binary, words),
                _ => null
            };

            if (match == null || !Enabled(changes, match.Change) ||
                first != null && (match.Change != first.Change || match.Description != first.Description))
            {
                return null;
            }

            first ??= match;
            evidence.AddRange(match.Evidence);
        }

        return first == null || ChangedInput(blocks) ? null : first with { Evidence = [.. evidence] };
    }

    private static bool ChangedInput(BasicBlock[] blocks)
    {
        foreach (var block in blocks)
        {
            foreach (var root in block.Operations.Append(block.BranchValue).OfType<IOperation>())
            {
                foreach (var op in root.DescendantsAndSelf())
                {
                    if (MayInvokeCapture(op) || op is IAssignmentOperation or IIncrementOrDecrementOperation or
                        IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out })
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private static Match? OppositeCall(IInvocationOperation call, string[] words, SemanticModel model,
        CancellationToken token)
    {
        var name = Target(call);

        if (name == "System.Linq.Enumerable.ToArray" && call.Arguments is [var source] &&
            Unwrap(source.Value) is IInvocationOperation inner)
        {
            return Materialized(inner, call, words, model, token);
        }

        if (call.Arguments.Any(a => !Parameter(a.Value)) || call.Instance != null && !Parameter(call.Instance))
        {
            return null;
        }

        var count = call.Arguments.Length;
        var change = name switch
        {
            "System.Linq.Enumerable.Intersect" when count == 2 && words is ["union"] => Change.Sets,
            "System.Linq.Enumerable.Sum" when count == 1 && words is ["average"] or ["get" or "calculate", "average"]
                => Change.Aggregate,
            "System.Linq.Enumerable.Average" when count == 1 && words is ["sum"] or ["get" or "calculate", "sum"]
                => Change.Aggregate,
            "System.Linq.Enumerable.Skip" when count == 2 && words is ["take", "page" or "rows" or "items"]
                => Change.Take,
            "System.IO.Path.GetFileName" when count == 1 && words is ["get", "extension"] => Change.Paths,
            "System.IO.Path.GetExtension" when count == 1 && words is ["get", "directory"] => Change.Paths,
            "System.Math.Cos" or "System.MathF.Cos" when words is ["sin" or "sine"] => Change.Trig,
            "System.Math.Sin" or "System.MathF.Sin" when words is ["cos" or "cosine"] => Change.Trig,
            "string.TrimStart" when words is ["trim", "end"] => Change.Trim,
            "string.TrimEnd" when words is ["remove", "leading"] => Change.Trim,
            _ => Change.None
        };

        return change == Change.None ? null : new Match(change, Label.Contradiction, $"returns the result of {name}", call);
    }

    private static string Target(IInvocationOperation call)
    {
        var method = call.TargetMethod.ReducedFrom ?? call.TargetMethod;

        return method.ContainingType.SpecialType == SpecialType.System_String
            ? $"string.{method.Name}"
            : MethodFacts.Target(method.OriginalDefinition);
    }

    private static Match? Materialized(IInvocationOperation inner, IInvocationOperation outer, string[] words,
        SemanticModel model, CancellationToken token)
    {
        if (inner.Arguments is not [var source, var argument] || !Parameter(source.Value))
        {
            return null;
        }

        var target = Target(inner);

        if (target == "System.Linq.Enumerable.Take" && Parameter(argument.Value) &&
            argument.Value.Type?.SpecialType == SpecialType.System_Int32 &&
            words is ["skip", "rows" or "items" or "page"])
        {
            return new Match(Change.SkipArray, Label.Contradiction, "takes elements before creating the array",
                inner, outer);
        }

        var direction = target switch
        {
            "System.Linq.Enumerable.OrderByDescending" when words is ["sort", "ascending"] => "descending",
            "System.Linq.Enumerable.OrderBy" when words is ["sort", "descending"] => "ascending",
            _ => null
        };

        if (direction == null || argument.Value is not IDelegateCreationOperation
                { Target: IFlowAnonymousFunctionOperation lambda } ||
            model.GetOperation(lambda.Syntax, token) is not IAnonymousFunctionOperation
            {
                Symbol.Parameters: [var parameter],
                Body.Operations: [IReturnOperation { ReturnedValue: IParameterReferenceOperation key }]
            } || !Same(key.Parameter, parameter))
        {
            return null;
        }

        return new Match(Change.OrderArray, Label.Contradiction,
            $"sorts in {direction} order before creating the array", inner, outer);
    }

    private static Match? Numeric(IBinaryOperation result, string[] words)
    {
        if (result.OperatorMethod != null || result.IsLifted)
        {
            return null;
        }

        if (words is ["is", "odd"] && result.OperatorKind == BinaryOperatorKind.Equals &&
            Constant(result.RightOperand, 0) && result.LeftOperand is IBinaryOperation
            {
                OperatorKind: BinaryOperatorKind.Remainder, OperatorMethod: null, IsLifted: false
            } remainder && Integer(remainder.LeftOperand) && Constant(remainder.RightOperand, 2))
        {
            return new Match(Change.Parity, Label.Contradiction, "tests for a zero remainder after division by two",
                result);
        }

        if (words is ["is", "positive"] && result.OperatorKind == BinaryOperatorKind.LessThan &&
            Parameter(result.LeftOperand) && result.LeftOperand.Type?.SpecialType is SpecialType.System_Int32
                or SpecialType.System_Int64 or SpecialType.System_Decimal or SpecialType.System_Double
                or SpecialType.System_Single && Constant(result.RightOperand, 0))
        {
            return new Match(Change.Sign, Label.Contradiction, "tests whether the argument is below zero", result);
        }

        if (!Integer(result.LeftOperand) || !Constant(result.RightOperand, 1))
        {
            return null;
        }

        return result.OperatorKind switch
        {
            BinaryOperatorKind.Subtract when words is ["increment"] =>
                new Match(Change.Step, Label.Contradiction, "subtracts one from the argument", result),
            BinaryOperatorKind.Add when words is ["decrement"] =>
                new Match(Change.Step, Label.Contradiction, "adds one to the argument", result),
            _ => null
        };
    }

    private static bool Integer(IOperation op) => Parameter(op) &&
        op.Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64
            or SpecialType.System_UInt32 or SpecialType.System_UInt64;

    private static bool Constant(IOperation op, int expected) => op.ConstantValue.Value switch
    {
        int value => value == expected,
        long value => value == expected,
        uint value => value == expected,
        ulong value => value == (ulong)expected,
        float value => value == expected,
        double value => value == expected,
        decimal value => value == expected,
        _ => false
    };
}
