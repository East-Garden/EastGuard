using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

public static partial class NamingChecks
{
    // One instance per method. Keep the operations only until their physical spans have been selected.
    private sealed class BoundMethod(IMethodSymbol method, SemanticModel model, CancellationToken token)
    {
        private readonly HashSet<IParameterSymbol> _reassigned = new(SymbolEqualityComparer.Default);
        private int _characters;
        private int _operations;

        public List<IOperation> Returns { get; } = [];
        public List<IOperation> DirectResults { get; } = [];
        public Evidence? Assignment { get; private set; }
        public Evidence? Persistence { get; private set; }
        public Evidence? Behavior { get; private set; }
        public bool MayChangeInputs { get; private set; }
        public int ParameterCount => method.Parameters.Length;
        public bool OnlyResult => _operations == 1 && Returns.Count == 1;
        public string Owner => method.ContainingType.Name;

        public IOperation? Original(IOperation op) => model.GetOperation(op.Syntax, token);

        public NamingReview Review(TextSpan identifier, string id, Evidence evidence, string question)
        {
            var message = $"{method.ContainingType}.{method.Name} {evidence.Description}. {question}";
            var sites = evidence.Sites.Select(s => s.Syntax.Span)
                .ToImmutableArray();

            return new NamingReview(id, identifier, message, sites);
        }

        public bool Collect(ControlFlowGraph graph)
        {
            if (!TryRecordName(method.Name) || !TryRecordName(method.ContainingType.ToDisplayString()) ||
                !TryRecordName(method.ReturnType.ToDisplayString()) ||
                !method.Parameters.All(p => TryRecordName(p.Type.ToDisplayString())))
            {
                return false;
            }

            foreach (var block in graph.Blocks)
            {
                token.ThrowIfCancellationRequested();

                if (!block.IsReachable)
                {
                    continue;
                }

                foreach (var operation in block.Operations)
                {
                    if (!Visit(operation))
                    {
                        return false;
                    }
                }

                if (block.BranchValue == null)
                {
                    continue;
                }

                // A condition in a guard cannot support a claim about the result.
                if (block.FallThroughSuccessor?.Semantics == ControlFlowBranchSemantics.Return &&
                    !AddReturn(block.BranchValue))
                {
                    return false;
                }

                if (!Visit(block.BranchValue))
                {
                    return false;
                }
            }

            return true;
        }

        private bool Visit(IOperation root)
        {
            // Nested function bodies live in their own control-flow graphs.
            foreach (var op in root.DescendantsAndSelf())
            {
                token.ThrowIfCancellationRequested();
                MayChangeInputs |= MayInvokeCapture(op) || op is IAssignmentOperation or
                    IIncrementOrDecrementOperation or
                    IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out };

                var supported = op switch
                {
                    IInvalidOperation or IDynamicInvocationOperation => false,
                    IReturnOperation { Kind: OperationKind.YieldReturn or OperationKind.YieldBreak } => false,
                    IInvocationOperation { IsImplicit: false } call => AddCall(call),
                    IAssignmentOperation assignment => AddWrite(assignment.Target),
                    IIncrementOrDecrementOperation increment => AddWrite(increment.Target),
                    _ => true
                };

                if (!supported)
                {
                    return false;
                }
            }

            return true;
        }

        private bool AddReturn(IOperation expression)
        {
            var result = DirectResult(expression);
            Returns.Add(expression);
            DirectResults.Add(result);

            if (result is IBinaryOperation { OperatorMethod: null } binary)
            {
                if (binary.OperatorKind is BinaryOperatorKind.Add or BinaryOperatorKind.Subtract or
                    BinaryOperatorKind.Multiply or BinaryOperatorKind.Divide or BinaryOperatorKind.Remainder)
                {
                    Behavior ??= new Evidence($"returns the result of {binary.OperatorKind}", binary);
                }

                return TryRecordOperation(binary.OperatorKind.ToString(), binary.Type);
            }

            return result switch
            {
                IInvocationOperation call => TryRecordOperation(
                    Target(call.TargetMethod), call.Instance?.Type ?? call.TargetMethod.ContainingType),
                IUnaryOperation { OperatorMethod: null } unary =>
                    TryRecordOperation(unary.OperatorKind.ToString(), unary.Type),
                IMemberReferenceOperation member =>
                    TryRecordOperation(Target(member.Member), member.Member.ContainingType),
                _ => TryRecordOperation("value", result.Type)
            };
        }

        private bool AddCall(IInvocationOperation call)
        {
            var target = Target(call.TargetMethod);

            if (!TryRecordOperation(target, call.Instance?.Type ?? call.TargetMethod.ContainingType))
            {
                return false;
            }

            if (Same(call.TargetMethod.OriginalDefinition, method.OriginalDefinition) || Incidental(target))
            {
                return true;
            }

            if (!target.StartsWith("System.Threading.Tasks.", StringComparison.Ordinal))
            {
                Behavior ??= new Evidence($"calls {target}", call);
            }

            if (Split(call.TargetMethod.Name).FirstOrDefault() is
                "save" or "update" or "persist" or "delete" or "commit" or "insert" or "remove")
            {
                Persistence ??= new Evidence($"calls {target}", call);
            }

            return true;
        }

        private bool AddWrite(IOperation target)
        {
            string name;
            ITypeSymbol? type;
            bool external;

            switch (target)
            {
                case IMemberReferenceOperation member:
                    name = Target(member.Member);
                    type = member.Instance?.Type ?? member.Member.ContainingType;
                    external = member.Member.IsStatic || External(member.Instance);
                    break;
                case IArrayElementReferenceOperation element:
                    name = "element";
                    type = element.ArrayReference.Type;
                    external = External(element.ArrayReference);
                    break;
                case IParameterReferenceOperation parameter:
                    _reassigned.Add(parameter.Parameter);
                    name = parameter.Parameter.Name;
                    type = parameter.Type;
                    external = parameter.Parameter.RefKind == RefKind.Ref;
                    break;
                case ILocalReferenceOperation local:
                    return TryRecordOperation(local.Local.Name, local.Type);
                default:
                    return true;
            }

            if (!TryRecordOperation(name, type))
            {
                return false;
            }

            if (external && !Incidental(name))
            {
                Assignment ??= new Evidence($"writes to {name}", target);
                Behavior ??= Assignment;
            }

            return true;
        }

        private bool External(IOperation? receiver)
        {
            return IsThis(receiver) || receiver is IParameterReferenceOperation parameter &&
                !_reassigned.Contains(parameter.Parameter) &&
                (parameter.Parameter.RefKind == RefKind.Ref || parameter.Type?.IsReferenceType == true);
        }

        // Skip a method as a whole when its signatures or operations exceed the analysis budget.
        private bool TryRecordOperation(string name, ITypeSymbol? receiver) =>
            ++_operations <= MaxOperations && TryRecordName(name) && TryRecordName(receiver?.ToDisplayString() ?? "");

        private bool TryRecordName(string name)
        {
            _characters += name.Length;

            return name.Length <= MaxNameLength && _characters <= 2048;
        }
    }
}
