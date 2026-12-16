using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace EastGuard.Naming.Roslyn;

internal static partial class BoundPatterns
{
    private static Match? Mutation(MethodInput input, string[] words, string[] type, BasicBlock[] blocks,
        IOperation[] returns, SemanticModel model, Change changes, CancellationToken token)
    {
        if (returns.Length != 1 || RoslynClassifier.AnnouncesWrite(words))
        {
            return null;
        }

        var result = Unwrap(returns[0]);

        if (Enabled(changes, Change.Current) && words is ["current", ..] && input.ParameterTypes.IsEmpty &&
            result is IIncrementOrDecrementOperation { OperatorMethod: null, Target: IFieldReferenceOperation field } &&
            MatchesMember(field, words))
        {
            return new Match(Change.Current, Label.Write, $"changes {field.Field.Name} while returning the value",
                field);
        }

        if (result is not IMemberReferenceOperation returned || Incidental(returned))
        {
            return null;
        }

        if (Enabled(changes, Change.Preview) && words is ["preview", ..] &&
            !type.Any(w => w is "preview" or "view" or "renderer" or "display" or "component" or "editor") &&
            !words.Any(w => w is "and" or "or" or "then" or "with") && MatchesMember(returned, words))
        {
            return Preview(input, blocks, returned);
        }

        if (!Enabled(changes, Change.W1) || !RoslynClassifier.IsQuery(words) ||
            words.Contains("create") || words.Contains("initialize") ||
            returned.Instance is not IParameterReferenceOperation { Parameter.RefKind: RefKind.None,
                Type.IsReferenceType: true } parameter || returned.Member is not (IFieldSymbol or IPropertySymbol) ||
            returned.Member is IPropertySymbol { IsIndexer: true })
        {
            return null;
        }

        // A coalescing assignment lowers to a write through a captured lvalue. Reconcile it
        // with the original operation, without inferring an alias from a matching name.
        var operations = blocks.SelectMany(b => b.Operations.Append(b.BranchValue))
            .OfType<IOperation>().SelectMany(op => op.DescendantsAndSelf()).Take(513).ToArray();

        if (operations.Length > 512 || operations.Any(op => Reassigned(op, parameter.Parameter)))
        {
            return null;
        }

        var definitions = operations.OfType<IFlowCaptureOperation>().ToLookup(c => c.Id);

        foreach (var write in operations.OfType<ISimpleAssignmentOperation>())
        {
            token.ThrowIfCancellationRequested();

            if (write.Target is not IFlowCaptureReferenceOperation reference ||
                model.GetOperation(write.Syntax, token) is not ICoalesceAssignmentOperation
                    { Target: IMemberReferenceOperation original } ||
                !SameTarget(original, returned) || ResolveCapture(reference, definitions) is not
                    IMemberReferenceOperation captured || !SameTarget(captured, original) ||
                captured.Syntax.Span != original.Syntax.Span)
            {
                continue;
            }

            return new Match(Change.W1, Label.Write,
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
            if (!seen.Add(next.Id) || definitions[next.Id].ToArray() is not [var capture])
            {
                return null;
            }

            value = capture.Value;
        }

        return value;
    }

    private static bool SameTarget(IMemberReferenceOperation a, IMemberReferenceOperation b) =>
        Same(a.Member, b.Member) && a.Instance is IParameterReferenceOperation left &&
        b.Instance is IParameterReferenceOperation right && Same(left.Parameter, right.Parameter);

    private static bool Incidental(IMemberReferenceOperation target) =>
        RoslynClassifier.IsIncidental(MethodFacts.Target(target.Member));

    private static bool Instance(IMemberReferenceOperation member) =>
        member.Instance is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance }
        && !Incidental(member);

    private static bool MatchesMember(IMemberReferenceOperation target, string[] words) =>
        Instance(target) && words.Length > 1 &&
        RoslynClassifier.Split(target.Member.Name).SequenceEqual(words.Skip(1));

    private static Match? Preview(MethodInput input, BasicBlock[] blocks, IMemberReferenceOperation returned)
    {
        if (input.ParameterTypes.Length != 1 || blocks.Any(b => b.ConditionKind != ControlFlowConditionKind.None))
        {
            return null;
        }

        if (blocks is not [_, var body, _] || body.Operations is not
            [
                IExpressionStatementOperation { Operation: ISimpleAssignmentOperation first },
                IExpressionStatementOperation { Operation: ISimpleAssignmentOperation second }
            ] || first.Target is not IMemberReferenceOperation primary ||
            second.Target is not IMemberReferenceOperation other || !Instance(primary) || !Instance(other) ||
            !Same(primary.Member, returned.Member) || Same(primary.Member, other.Member))
        {
            return null;
        }

        var value = Unwrap(first.Value);
        var fromInput = Parameter(value) || value is IInvocationOperation
        {
            Instance: IParameterReferenceOperation, Arguments.Length: 0,
            TargetMethod.ContainingType.SpecialType: SpecialType.System_String,
            TargetMethod.Name: "Trim" or "ToLowerInvariant" or "ToUpperInvariant"
        };

        return fromInput ? new Match(Change.Preview, Label.Write,
            $"changes {primary.Member.Name} and {other.Member.Name} before returning {primary.Member.Name}",
            primary, other) : null;
    }
}
