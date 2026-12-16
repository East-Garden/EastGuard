using System.Collections.Immutable;

namespace EastGuard.Naming.Roslyn;

// Each switch is a separately measurable change. Only evaluation accepts overrides.
[Flags]
internal enum Change
{
    None = 0,
    W1 = 1,
    Current = 1 << 1,
    Preview = 1 << 2,
    Sets = 1 << 3,
    Aggregate = 1 << 4,
    Take = 1 << 5,
    Paths = 1 << 6,
    Trig = 1 << 7,
    Trim = 1 << 8,
    SkipArray = 1 << 9,
    OrderArray = 1 << 10,
    Step = 1 << 11,
    Sign = 1 << 12,
    Parity = 1 << 13,
    V0 = 1 << 14,
    Length = 1 << 15,
    LowerBound = 1 << 16,
    Replace = 1 << 17,
    Filter = 1 << 18,
    W2 = Current | Preview,
    C1 = Sets | Aggregate | Take | Paths | Trig | Trim,
    C2 = SkipArray | OrderArray,
    C3 = Step | Sign | Parity,
    V1 = Length | LowerBound,
    V2 = Replace | Filter,
    All = W1 | W2 | C1 | C2 | C3 | V0 | V1 | V2
}

internal sealed record Refinement(Change Change, Label Label, string Description, ImmutableArray<string> EvidenceIds)
{
    // Frozen comparison decisions in docs/RoslynNaming.md. Other switches are evaluation-only.
    public const Change Enabled = Change.W1 | Change.Current | Change.Take | Change.Paths |
        Change.Trig | Change.Trim | Change.C2 | Change.Step | Change.Parity | Change.V0 | Change.V1 | Change.V2;

    public static Change Parse(string value)
    {
        var selected = Change.None;

        foreach (var name in value.Split(','))
        {
            if (!Enum.GetNames<Change>().Contains(name) || !Enum.TryParse<Change>(name, out var item) ||
                item == Change.None || (selected & item) != 0)
            {
                throw new ArgumentException("Expected distinct, named Roslyn changes such as W1,C1,C2.");
            }

            selected |= item;
        }

        return selected;
    }
}
