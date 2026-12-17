using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Analysis.Rules;

public static partial class NamingChecks
{
    private static Evidence? Contradiction(BoundMethod scope, string[] words)
    {
        if (scope.Returns.Count == 0 || scope.MayChangeInputs || words.Contains("not"))
        {
            return null;
        }

        // Every reachable result must contradict the same promise. Include unrecognized returns in this test.
        var opposites = words.Select(Opposite)
            .OfType<string>()
            .Distinct()
            .ToArray();

        // Applying a lower bound takes the greater value. An upper bound takes the lesser.
        if (opposites.Length == 1 && opposites[0] is "min" or "max" &&
            words[0] is "apply" or "clamp" or "enforce" or "ensure" or "limit")
        {
            return null;
        }

        if (opposites.Length == 1)
        {
            var names = scope.DirectResults.Select(result => ResultName(scope, result))
                .ToArray();

            if (names.All(n => Result(n) == opposites[0]))
            {
                var details = names.Distinct()
                    .Select(n => $"returns the result of {n}");

                return new Evidence(string.Join(" and ", details), [.. scope.DirectResults]);
            }
        }

        // The narrow operation pairs require the unmodified input and the original return expression.
        string? description = null;
        var phrase = string.Join(" ", words);
        var evidence = new List<IOperation>();

        foreach (var result in scope.Returns)
        {
            var match = result switch
            {
                IInvocationOperation call => OppositeCall(scope, call, phrase),
                IBinaryOperation binary when scope.ParameterCount == 1 => Numeric(binary, phrase),
                _ => null
            };

            if (match == null || description != null && description != match.Description)
            {
                return null;
            }

            description = match.Description;
            evidence.AddRange(match.Sites);
        }

        return description != null && evidence.Count <= MaxOperations
            ? new Evidence(description, [.. evidence])
            : null;
    }

    private static IOperation DirectResult(IOperation result)
    {
        while (true)
        {
            switch (result)
            {
                case IConversionOperation { OperatorMethod: null } conversion:
                    result = conversion.Operand;
                    break;
                case IAwaitOperation awaited:
                    result = awaited.Operation;
                    break;
                case IInvocationOperation { TargetMethod.Name: "FromResult", Arguments.Length: 1 } task
                    when Target(task.TargetMethod) == "System.Threading.Tasks.Task.FromResult":
                    result = task.Arguments[0].Value;
                    break;
                default:
                    return result;
            }
        }
    }

    private static string ResultName(BoundMethod scope, IOperation result) => result switch
    {
        IInvocationOperation call when DirectArguments(scope, call) => Target(call.TargetMethod),
        IBinaryOperation { OperatorMethod: null, IsLifted: false } binary
            when DirectOperand(binary.LeftOperand) && DirectOperand(binary.RightOperand) =>
                binary.OperatorKind.ToString(),
        _ => ""
    };

    private static bool DirectOperand(IOperation value) => IsParameter(value) || value is ILiteralOperation;

    private static bool DirectArguments(BoundMethod scope, IInvocationOperation call)
    {
        if (call.TargetMethod.ContainingType.Name is "Math" or "MathF")
        {
            return call.Arguments.All(a => DirectOperand(a.Value));
        }

        // Require an unchanged LINQ source. A comparer or a transformed key can reverse the result.
        if (call.Arguments.Length is < 1 or > 2 || call.Arguments[0].Parameter?.Ordinal != 0 ||
            !IsParameter(call.Arguments[0].Value))
        {
            return false;
        }

        if (call.Arguments.Length == 1)
        {
            return true;
        }

        var argument = call.Arguments[1];

        return argument.Parameter?.Name switch
        {
            "keySelector" or "selector" => IdentitySelector(scope, argument.Value),
            "predicate" => IsParameter(argument.Value) || Selector(scope, argument.Value) != null,
            _ => false
        };
    }

    private static bool IdentitySelector(BoundMethod scope, IOperation value) =>
        Selector(scope, value) is { Parameter: var parameter, Result: IParameterReferenceOperation key } &&
        Same(key.Parameter, parameter);

    private static string? Opposite(string word) => word switch
    {
        "maximum" or "max" or "largest" or "highest" or "greatest" => "min",
        "minimum" or "min" or "smallest" or "lowest" or "least" => "max",
        "first" or "earliest" => "last",
        "last" or "latest" => "first",
        "ascending" or "asc" => "descending",
        "descending" or "desc" => "ascending",
        "floor" => "ceiling",
        "ceiling" or "ceil" => "floor",
        "all" => "any",
        "any" => "all",
        "sum" or "add" or "plus" => "subtract",
        "difference" or "subtract" or "minus" => "add",
        "product" or "multiply" => "divide",
        "quotient" or "divide" => "multiply",
        "equal" or "equals" => "notEqual",
        _ => null
    };

    private static string? Result(string target)
    {
        var separator = target.LastIndexOf('.');

        if (separator <= 0)
        {
            return target is "Add" or "Subtract" or "Multiply" or "Divide" ? target.ToLowerInvariant() :
                target == "NotEquals" ? "notEqual" : null;
        }

        var type = target.Substring(0, separator);
        var member = target.Substring(separator + 1);

        return (type, member) switch
        {
            ("System.Math" or "System.MathF", "Min" or "Max" or "Floor" or "Ceiling") => member.ToLowerInvariant(),
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "Min" or "MinBy") => "min",
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "Max" or "MaxBy") => "max",
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "First" or "FirstOrDefault") => "first",
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "Last" or "LastOrDefault") => "last",
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "Any" or "All") => member.ToLowerInvariant(),
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "Order" or "OrderBy") => "ascending",
            ("System.Linq.Enumerable" or "System.Linq.Queryable", "OrderDescending" or "OrderByDescending")
                => "descending",
            _ => null
        };
    }

    private static Evidence? OppositeCall(BoundMethod scope, IInvocationOperation call, string phrase)
    {
        var name = Target(call);

        if (name == "System.Linq.Enumerable.ToArray" && call.Arguments.Length == 1 &&
            Unwrap(call.Arguments[0].Value) is IInvocationOperation inner)
        {
            return Materialized(inner, call, phrase, scope);
        }

        if (call.Arguments.Any(a => !IsParameter(a.Value)) || call.Instance != null && !IsParameter(call.Instance))
        {
            return null;
        }

        var mismatch = name switch
        {
            "System.Linq.Enumerable.Skip" => call.Arguments.Length == 2 &&
                phrase is "take page" or "take rows" or "take items",
            "System.IO.Path.GetFileName" => call.Arguments.Length == 1 && phrase == "get extension",
            "System.IO.Path.GetExtension" => call.Arguments.Length == 1 && phrase == "get directory",
            "System.Math.Cos" or "System.MathF.Cos" => phrase is "sin" or "sine",
            "System.Math.Sin" or "System.MathF.Sin" => phrase is "cos" or "cosine",
            "string.TrimStart" => phrase == "trim end",
            "string.TrimEnd" => phrase == "remove leading",
            _ => false
        };

        return mismatch ? new Evidence($"returns the result of {name}", call) : null;
    }

    private static Evidence? Materialized(IInvocationOperation inner, IInvocationOperation outer, string phrase,
        BoundMethod scope)
    {
        if (inner.Arguments.Length != 2 || !IsParameter(inner.Arguments[0].Value))
        {
            return null;
        }

        var target = Target(inner);
        var argument = inner.Arguments[1];

        if (target == "System.Linq.Enumerable.Take" && IsParameter(argument.Value) &&
            argument.Value.Type?.SpecialType == SpecialType.System_Int32 &&
            phrase is "skip rows" or "skip items" or "skip page")
        {
            return new Evidence("takes elements before creating the array", inner, outer);
        }

        var direction = target switch
        {
            "System.Linq.Enumerable.OrderByDescending" when phrase == "sort ascending" => "descending",
            "System.Linq.Enumerable.OrderBy" when phrase == "sort descending" => "ascending",
            _ => null
        };

        if (direction == null || !IdentitySelector(scope, argument.Value))
        {
            return null;
        }

        return new Evidence($"sorts in {direction} order before creating the array", inner, outer);
    }

    private static Evidence? Numeric(IBinaryOperation result, string phrase)
    {
        if (result.OperatorMethod != null || result.IsLifted)
        {
            return null;
        }

        if (phrase == "is odd" && result.OperatorKind == BinaryOperatorKind.Equals &&
            Constant(result.RightOperand, 0) && result.LeftOperand is IBinaryOperation
            {
                OperatorKind: BinaryOperatorKind.Remainder, OperatorMethod: null, IsLifted: false
            } remainder && Integer(remainder.LeftOperand) && Constant(remainder.RightOperand, 2))
        {
            return new Evidence("tests for a zero remainder after division by two", result);
        }

        if (!Integer(result.LeftOperand) || !Constant(result.RightOperand, 1))
        {
            return null;
        }

        return result.OperatorKind switch
        {
            BinaryOperatorKind.Subtract when phrase == "increment" =>
                new Evidence("subtracts one from the argument", result),
            BinaryOperatorKind.Add when phrase == "decrement" =>
                new Evidence("adds one to the argument", result),
            _ => null
        };
    }

    private static bool Integer(IOperation op) => IsParameter(op) &&
        op.Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64
            or SpecialType.System_UInt32 or SpecialType.System_UInt64;

    private static bool Constant(IOperation op, int expected) => op.ConstantValue switch
    {
        { HasValue: true, Value: int value } => value == expected,
        { HasValue: true, Value: long value } => value == expected,
        { HasValue: true, Value: uint value } => value == expected,
        { HasValue: true, Value: ulong value } => value == (ulong)expected,
        _ => false
    };
}
