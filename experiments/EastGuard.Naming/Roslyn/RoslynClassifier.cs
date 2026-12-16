using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace EastGuard.Naming.Roslyn;

internal sealed class RoslynClassifier : IClassifier
{
    private static readonly Regex Words = new(
        @"\p{Lu}+(?!\p{Ll})|\p{Lu}?\p{Ll}+|\p{Lo}+|\d+",
        RegexOptions.CultureInvariant);

    public Task<ImmutableArray<Prediction>> ClassifyAsync(ImmutableArray<MethodInput> inputs, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var predictions = ImmutableArray.CreateBuilder<Prediction>(inputs.Length);

        foreach (var input in inputs)
        {
            token.ThrowIfCancellationRequested();
            predictions.Add(Predict(input));
        }

        return Task.FromResult(predictions.MoveToImmutable());
    }

    public static Prediction Predict(MethodInput input)
    {
        if (input.Truncated)
        {
            return new Prediction(input.CaseId, Label.Uncertain, [], "Method facts exceed the input budget.");
        }

        var words = Split(input.Name);
        var write = Write(input, words);

        if (!write.IsEmpty)
        {
            return new Prediction(input.CaseId, Label.Write, write);
        }

        var opposite = Contradiction(input, words);

        if (!opposite.IsEmpty)
        {
            return new Prediction(input.CaseId, Label.Contradiction, opposite);
        }

        var vague = Vague(input, words);

        return new Prediction(input.CaseId, vague.IsEmpty ? Label.Clear : Label.Vague, vague);
    }

    public static Prediction PredictLocal(LocalMethod method) =>
        method.Refinement is { } change
            ? new Prediction(method.Input.CaseId, change.Label, change.EvidenceIds)
            : Predict(method.Input);

    public static ImmutableArray<string> Support(LocalMethod method, Label label) =>
        method.Refinement is { } change
            ? label == change.Label ? change.EvidenceIds : []
            : Support(method.Input, label);

    public static bool IsCandidate(MethodInput input)
    {
        if (input.Truncated || input.Operations.IsEmpty)
        {
            return false;
        }

        var words = Split(input.Name);

        return IsQuery(words) || IsGeneric(words) || words.Any(w => Opposite(w) != null);
    }

    /// <summary>Ground model reviews in local facts. Uncertain and clear answers never cite evidence.</summary>
    public static ImmutableArray<string> Support(MethodInput input, Label label)
    {
        if (input.Truncated || label is Label.Clear or Label.Uncertain)
        {
            return [];
        }

        var words = Split(input.Name);

        return label switch
        {
            Label.Write => Write(input, words, allowImplicitQuery: true),
            Label.Contradiction => Contradiction(input, words),
            Label.Vague => Vague(input, words, allowAbbreviation: true),
            _ => []
        };
    }

    internal static string[] Split(string name) =>
        Words.Matches(name)
            .Select(m => m.Value.ToLowerInvariant())
            .Where(w => w != "async")
            .ToArray();

    internal static bool IsQuery(string[] words) =>
        words.FirstOrDefault() is "is" or "can" or "has" or "are" or "was" or "should" or "does" or "will" or
            "contains" or "exists" or "check" or "validate" or "get" or "find" or "lookup" or "read" or "load" or
            "search" or "query" or "fetch" or "compute" or "calculate" or "count" or "inspect" or "list" or
            "peek" or "determine" or "evaluate" or "requires" or "needs" or "allows";

    internal static bool AnnouncesWrite(string[] words) =>
        words.SkipWhile(w => w is not ("and" or "or" or "then" or "with"))
            .Any(w => w is "save" or "persist" or "update" or "delete" or "remove" or "record" or "add" or
                "set" or "write" or "mark" or "increment" or "reset" or "store" or "change" or "commit");

    private static bool IsExternalWrite(Fact fact) =>
        fact.Kind is OperationKind.ParameterWrite or OperationKind.InstanceWrite or OperationKind.StaticWrite;

    private static bool IsIncidental(Fact fact) => IsIncidental(fact.Target);

    internal static bool IsIncidental(string target) =>
        Split(target).Any(w => w is "cache" or "cached" or "logger" or "logging" or "log" or "trace" or
            "debug" or "console" or "telemetry" or "metrics");

    private static ImmutableArray<string> Write(MethodInput input, string[] words, bool allowImplicitQuery = false)
    {
        if (AnnouncesWrite(words) || !IsQuery(words) &&
            !(allowImplicitQuery && words.FirstOrDefault() is "show" or "retrieve" or "verify" or "measure"))
        {
            return [];
        }

        var assignment = input.Operations.FirstOrDefault(f => IsExternalWrite(f) && !IsIncidental(f));

        if (assignment == null)
        {
            return [];
        }

        var call = input.Operations.FirstOrDefault(f => f.Kind == OperationKind.Call && !f.IsSelf &&
            !IsIncidental(f) && Split(f.Target.Split('.').Last()).FirstOrDefault() is
                "save" or "update" or "persist" or "delete" or "commit" or "insert" or "remove");

        return call == null ? [assignment.Id] : [assignment.Id, call.Id];
    }

    private static ImmutableArray<string> Contradiction(MethodInput input, string[] words)
    {
        var opposites = words.Select(Opposite).OfType<string>().Distinct().ToArray();

        if (opposites.Length != 1)
        {
            return [];
        }

        var returns = input.Operations.Where(f => f.Kind == OperationKind.Return).ToArray();

        if (returns.Length == 0 || !returns.All(f => !f.IsSelf && Result(f.Target) == opposites[0]))
        {
            return [];
        }

        return [.. returns.Select(f => f.Id)];
    }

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

        var type = target[..separator];
        var member = target[(separator + 1)..];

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

    internal static bool IsGeneric(string[] words) =>
        words.FirstOrDefault() is "process" or "do" or "handle" or "execute" or "run" or "perform" or "manage" or
            "apply" or "compute" or "calculate" or "work" or "action" or "transform" or "operate" &&
        words.Skip(1).All(w => w is "data" or "work" or "stuff" or "thing" or "things" or "it" or "this" or
            "task" or "item" or "items" or "value" or "values" or "info" or "action" or "something" or "operation");

    private static ImmutableArray<string> Vague(MethodInput input, string[] words, bool allowAbbreviation = false)
    {
        if (!IsGeneric(words) && !(allowAbbreviation && words.Length == 1 && words[0] is "proc" or "calc" or "exec"))
        {
            return [];
        }

        if (words.Length == 1 && Split(input.ContainingType).LastOrDefault() is
            "handler" or "processor" or "calculator" or "command" or "job" or "worker" or "callback")
        {
            return [];
        }

        var evidence = input.Operations.FirstOrDefault(f => !f.IsSelf && !IsIncidental(f) &&
            (IsExternalWrite(f) || f.Kind == OperationKind.Return && f.Target is "Add" or "Subtract" or
                "Multiply" or "Divide" or "Remainder" ||
            f.Kind == OperationKind.Call && !f.Target.StartsWith("System.Threading.Tasks.", StringComparison.Ordinal)));

        return evidence == null ? [] : [evidence.Id];
    }
}
