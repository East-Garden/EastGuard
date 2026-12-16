namespace EastGuard.Analysis.Rules;

public sealed class ArchitectureGraph(IReadOnlyList<ArchitectureProject> projects)
{
    public IReadOnlyList<ArchitectureProject> Projects { get; } = projects;

    public IEnumerable<string> FindApplicationRoutes(int origin, CancellationToken cancellationToken)
    {
        if (Projects[origin].Role != "presentation")
        {
            yield break;
        }

        var previous = new Dictionary<int, int> { [origin] = origin };
        var pending = new Queue<int>();
        pending.Enqueue(origin);

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = pending.Dequeue();

            foreach (var next in Projects[current].References)
            {
                if (previous.ContainsKey(next))
                {
                    continue;
                }

                previous.Add(next, current);
                pending.Enqueue(next);

                if (Projects[next].Role == "application")
                {
                    yield return FormatRoute(origin, next, previous);
                }
            }
        }
    }

    private string FormatRoute(int origin, int destination, Dictionary<int, int> previous)
    {
        var path = new Stack<string>();
        var node = destination;

        while (node != origin)
        {
            path.Push(Projects[node].Label);
            node = previous[node];
        }

        path.Push(Projects[origin].Label);

        return " via " + string.Join(" -> ", path) + ".";
    }
}
