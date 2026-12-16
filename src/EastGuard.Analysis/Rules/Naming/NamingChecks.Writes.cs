using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Analysis.Rules;

public static partial class NamingChecks
{
    private static bool IsQuery(string[] words) =>
        words.FirstOrDefault() is "is" or "can" or "has" or "are" or "was" or "should" or "does" or "will" or
            "contains" or "exists" or "check" or "validate" or "get" or "find" or "lookup" or "read" or "load" or
            "search" or "query" or "fetch" or "compute" or "calculate" or "count" or "inspect" or "list" or
            "peek" or "determine" or "evaluate" or "requires" or "needs" or "allows";

    private static bool AnnouncesWrite(string[] words) =>
        words.SkipWhile(w => w is not ("and" or "or" or "then" or "with"))
            .Any(w => w is "save" or "persist" or "update" or "delete" or "remove" or "record" or "add" or
                "set" or "write" or "mark" or "increment" or "reset" or "store" or "change" or "commit");

    private static bool IsThis(IOperation? receiver) =>
        receiver is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance };

    private static Evidence? Write(BoundMethod scope, string[] words, ControlFlowGraph graph)
    {
        if (AnnouncesWrite(words))
        {
            return null;
        }

        if (words.Length > 1 && words[0] == "current" && scope.ParameterCount == 0 &&
            scope.Returns.Count == 1 && Unwrap(scope.Returns[0]) is IIncrementOrDecrementOperation
                { OperatorMethod: null, Target: IFieldReferenceOperation field } &&
            IsThis(field.Instance) && !Incidental(Target(field.Field)) &&
            Split(field.Field.Name).SequenceEqual(words.Skip(1)))
        {
            return new Evidence($"changes {field.Field.Name} while returning the value", field);
        }

        if (!IsQuery(words))
        {
            return null;
        }

        if (scope.Assignment is { } assignment)
        {
            return scope.Persistence is { } call
                ? new Evidence($"{assignment.Description} and {call.Description}", assignment.Sites[0], call.Sites[0])
                : assignment;
        }

        if (words.Contains("create") || words.Contains("initialize") || scope.Returns.Count != 1 ||
            Unwrap(scope.Returns[0]) is not IMemberReferenceOperation returned || Incidental(Target(returned.Member)) ||
            returned.Instance is not IParameterReferenceOperation { Parameter.RefKind: RefKind.None,
                Type.IsReferenceType: true } parameter || returned.Member is not (IFieldSymbol or IPropertySymbol) ||
            returned.Member is IPropertySymbol { IsIndexer: true })
        {
            return null;
        }

        // A coalescing assignment lowers to a write through a captured lvalue. Reconcile it
        // with the original operation, without inferring an alias from a matching name.
        var operations = graph.Blocks.Where(b => b.IsReachable)
            .SelectMany(b => b.Operations.Append(b.BranchValue))
            .OfType<IOperation>()
            .SelectMany(op => op.DescendantsAndSelf())
            .Take(513)
            .ToArray();

        if (operations.Length > 512 || operations.Any(op => Reassigned(op, parameter.Parameter)))
        {
            return null;
        }

        var definitions = operations.OfType<IFlowCaptureOperation>()
            .ToLookup(c => c.Id);

        foreach (var write in operations.OfType<ISimpleAssignmentOperation>())
        {
            if (write.Target is not IFlowCaptureReferenceOperation reference ||
                scope.Original(write) is not ICoalesceAssignmentOperation
                    { Target: IMemberReferenceOperation original } ||
                !SameTarget(original, returned) || ResolveCapture(reference, definitions) is not
                    IMemberReferenceOperation captured || !SameTarget(captured, original) ||
                captured.Syntax.Span != original.Syntax.Span)
            {
                continue;
            }

            return new Evidence(
                $"may assign {original.Member.ContainingType.Name}.{original.Member.Name} when it is missing",
                original);
        }

        return null;
    }

    private static bool Reassigned(IOperation op, IParameterSymbol parameter)
    {
        if (op is IDeconstructionAssignmentOperation or ISimpleAssignmentOperation { IsRef: true } ||
            MayInvokeCapture(op))
        {
            return true;
        }

        var target = op switch
        {
            IAssignmentOperation assignment => assignment.Target,
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => argument.Value,
            _ => null
        };

        return target is IParameterReferenceOperation p && Same(parameter, p.Parameter);
    }

    private static IOperation? ResolveCapture(IFlowCaptureReferenceOperation reference,
        ILookup<CaptureId, IFlowCaptureOperation> definitions)
    {
        IOperation value = reference;
        var seen = new HashSet<CaptureId>();

        while (value is IFlowCaptureReferenceOperation next)
        {
            var matches = definitions[next.Id].ToArray();

            if (!seen.Add(next.Id) || matches.Length != 1)
            {
                return null;
            }

            value = matches[0].Value;
        }

        return value;
    }

    private static bool SameTarget(IMemberReferenceOperation a, IMemberReferenceOperation b) =>
        Same(a.Member, b.Member) && a.Instance is IParameterReferenceOperation left &&
        b.Instance is IParameterReferenceOperation right && Same(left.Parameter, right.Parameter);

    private static bool MayInvokeCapture(IOperation op) => op is IInvocationOperation
        { TargetMethod.MethodKind: MethodKind.LocalFunction or MethodKind.DelegateInvoke };
}
