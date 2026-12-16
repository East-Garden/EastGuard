using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Naming.Roslyn;

internal sealed class MethodFacts(IMethodSymbol method, SourceText text)
{
    private const int MaxParameters = 12;
    private const int MaxOperations = 24;
    private const int MaxCharacters = 2048;
    private readonly ImmutableArray<Fact>.Builder _facts = ImmutableArray.CreateBuilder<Fact>();
    private readonly ImmutableDictionary<string, Position>.Builder _locations =
        ImmutableDictionary.CreateBuilder<string, Position>();
    private readonly HashSet<IParameterSymbol> _reassigned = new(SymbolEqualityComparer.Default);
    private int _characters;
    private bool _truncated;

    public ImmutableDictionary<string, Position> Evidence => _locations.ToImmutable();

    public bool Collect(ControlFlowGraph graph, CancellationToken token)
    {
        foreach (var block in graph.Blocks)
        {
            token.ThrowIfCancellationRequested();

            if (!block.IsReachable)
            {
                continue;
            }

            foreach (var operation in block.Operations)
            {
                if (!Visit(operation, token))
                {
                    return false;
                }
            }

            if (block.BranchValue == null)
            {
                continue;
            }

            // Only a return edge supports a result claim. A comparison in an if condition does not.
            if (block.FallThroughSuccessor?.Semantics == ControlFlowBranchSemantics.Return)
            {
                AddReturn(block.BranchValue);
            }

            if (!Visit(block.BranchValue, token))
            {
                return false;
            }
        }

        return true;
    }

    public MethodInput CreateInput(string id, string split)
    {
        var parameters = method.Parameters
            .Take(MaxParameters)
            .Select(p => Bound(p.Type.ToDisplayString()))
            .ToImmutableArray();

        return new MethodInput(id, split, Bound(method.Name), Bound(method.ContainingType.ToDisplayString()),
            parameters, Bound(method.ReturnType.ToDisplayString()), _facts.ToImmutable(),
            _truncated || method.Parameters.Length > MaxParameters);
    }

    private bool Visit(IOperation root, CancellationToken token)
    {
        // A control-flow graph represents nested function bodies separately. Never descend into those bodies.
        foreach (var operation in root.DescendantsAndSelf())
        {
            token.ThrowIfCancellationRequested();

            switch (operation)
            {
                case IInvalidOperation or IDynamicInvocationOperation:
                case IReturnOperation { Kind: Microsoft.CodeAnalysis.OperationKind.YieldReturn or
                    Microsoft.CodeAnalysis.OperationKind.YieldBreak }:
                    return false;
                case IInvocationOperation { IsImplicit: false } call:
                    AddCall(call, OperationKind.Call);
                    break;
                case IAssignmentOperation assignment:
                    AddWrite(assignment.Target);
                    break;
                case IIncrementOrDecrementOperation increment:
                    AddWrite(increment.Target);
                    break;
            }
        }

        return true;
    }

    private void AddReturn(IOperation result)
    {
        while (true)
        {
            switch (result)
            {
                case IConversionOperation { OperatorMethod: null } conversion:
                    result = conversion.Operand;
                    continue;
                case IAwaitOperation awaited:
                    result = awaited.Operation;
                    continue;
                case IInvocationOperation { TargetMethod.Name: "FromResult", Arguments.Length: 1 } task
                    when Target(task.TargetMethod) == "System.Threading.Tasks.Task.FromResult":
                    result = task.Arguments[0].Value;
                    continue;
                case IInvocationOperation call:
                    AddCall(call, OperationKind.Return);
                    break;
                case IBinaryOperation { OperatorMethod: null } binary:
                    Add(result, OperationKind.Return, binary.OperatorKind.ToString(), binary.Type);
                    break;
                case IUnaryOperation { OperatorMethod: null } unary:
                    Add(result, OperationKind.Return, unary.OperatorKind.ToString(), unary.Type);
                    break;
                case IMemberReferenceOperation member:
                    Add(result, OperationKind.Return, Target(member.Member), member.Member.ContainingType);
                    break;
                default:
                    // Retain a placeholder to avoid interpreting a different return as the only possible result.
                    Add(result, OperationKind.Return, "value", result.Type);
                    break;
            }

            return;
        }
    }

    private void AddCall(IInvocationOperation call, OperationKind kind)
    {
        var target = call.TargetMethod;
        var self = SymbolEqualityComparer.Default.Equals(target.OriginalDefinition, method.OriginalDefinition);
        Add(call, kind, Target(target), call.Instance?.Type ?? target.ContainingType, self);
    }

    private void AddWrite(IOperation target)
    {
        switch (target)
        {
            case IMemberReferenceOperation member:
                var kind = member.Member.IsStatic ? OperationKind.StaticWrite : WriteKind(member.Instance);
                Add(target, kind, Target(member.Member), member.Instance?.Type ?? member.Member.ContainingType);
                break;
            case IArrayElementReferenceOperation element:
                Add(target, WriteKind(element.ArrayReference), "element", element.ArrayReference.Type);
                break;
            case IParameterReferenceOperation parameter:
                _reassigned.Add(parameter.Parameter);
                var write = parameter.Parameter.RefKind == RefKind.Ref
                    ? OperationKind.ParameterWrite
                    : OperationKind.LocalWrite;
                Add(target, write, parameter.Parameter.Name, parameter.Type);
                break;
            case ILocalReferenceOperation local:
                Add(target, OperationKind.LocalWrite, local.Local.Name, local.Type);
                break;
        }
    }

    private OperationKind WriteKind(IOperation? receiver)
    {
        if (receiver is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance })
        {
            return OperationKind.InstanceWrite;
        }

        if (receiver is IParameterReferenceOperation parameter && !_reassigned.Contains(parameter.Parameter) &&
            (parameter.Parameter.RefKind == RefKind.Ref || parameter.Type?.IsReferenceType == true))
        {
            return OperationKind.ParameterWrite;
        }

        // Aliases, value copies, newly created objects and unknown receiver chains cannot establish external effects.
        return OperationKind.LocalWrite;
    }

    internal static string Target(ISymbol symbol)
    {
        var name = $"{symbol.ContainingType}.{symbol.Name}";

        if (!name.StartsWith("System.", StringComparison.Ordinal))
        {
            return name;
        }

        // Prevent user types in System namespaces from impersonating framework result operations.
        var identity = symbol.ContainingAssembly.Identity;
        var key = Convert.ToHexString(identity.PublicKeyToken.AsSpan());
        var trusted = identity.Name switch
        {
            "System.Private.CoreLib" => key == "7CEC85D7BEA7798E",
            "System.Core" or "mscorlib" => key == "B77A5C561934E089",
            "System.Runtime" or "System.Linq" or "System.Linq.Queryable" => key == "B03F5F7F11D50A3A",
            "netstandard" => key == "CC7B13FFCD2DDD51",
            _ => false
        };

        return trusted ? name : $"other::{name}";
    }

    private void Add(IOperation operation, OperationKind kind, string target, ITypeSymbol? receiver, bool self = false)
    {
        if (_facts.Count >= MaxOperations)
        {
            _truncated = true;

            return;
        }

        var id = $"e{_facts.Count + 1}";
        _facts.Add(new Fact(id, kind, Bound(target), Bound(receiver?.ToDisplayString() ?? ""), self));
        _locations.Add(id, MethodExtractor.Locate(text, operation.Syntax.Span));
    }

    private string Bound(string value)
    {
        _characters += value.Length;

        if (value.Length > 160 || _characters > MaxCharacters)
        {
            _truncated = true;

            return "";
        }

        return value;
    }
}
