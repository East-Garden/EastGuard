using EastGuard.Cli.Banner;

namespace EastGuard.Tests;

public sealed class ShieldRendererTests
{
    [Theory]
    [InlineData(8, 16, 16)]
    [InlineData(9, 16, 16)]
    [InlineData(9, 20, 16)]
    [InlineData(10, 20, 16)]
    [InlineData(8, 20, 16)]
    [InlineData(8, 21, 16)]
    [InlineData(8, 24, 16)]
    [InlineData(12, 24, 16)]
    [InlineData(8, 16, 10)]
    [InlineData(9, 20, 10)]
    [InlineData(8, 24, 10)]
    public void Draw_CellProportions_KeepSymmetricOutlineAndOneConnectedSevenNodeTree(
        int cellWidth, int cellHeight, int shieldHeight)
    {
        var ratio = (double)cellHeight / cellWidth;
        var width = ShieldRenderer.CalculateWidth(shieldHeight, ratio);
        var rows = ShieldRenderer.Draw(width, shieldHeight, ratio);
        var pixels = ReadPixels(rows);
        var components = FindComponents(pixels);

        Assert.Equal(1, width % 2);
        Assert.InRange(Math.Abs(width * cellWidth / (double)(shieldHeight * cellHeight) - 0.8), 0, 0.09);

        foreach (var row in rows)
        {
            var reversed = new string(row.Reverse()
                .ToArray());
            Assert.Equal(row, reversed);
        }

        Assert.Equal(2, components.Count);
        var tree = Assert.Single(components, component => component.All(pixel => pixel.Y > 0));
        var sortedTreeRows = tree.GroupBy(pixel => pixel.Y)
            .OrderBy(row => row.Key);
        var nodeRows = new List<int[]>();

        foreach (var row in sortedTreeRows)
        {
            var sortedColumns = row.Select(pixel => pixel.X)
                .Order()
                .ToArray();
            nodeRows.Add(sortedColumns);
        }

        var partCounts = nodeRows.Select(CountRuns)
            .ToArray();
        Assert.Contains(1, partCounts);
        Assert.Contains(2, partCounts);
        Assert.Contains(4, partCounts);
        Assert.Equal(4, partCounts.Max());

        var rootRow = nodeRows[0];
        Assert.Contains(nodeRows, row => CountRuns(row) == 2 && row.Length == rootRow.Length * 2);
        var leaves = nodeRows[^1];
        var runs = CountRuns(leaves);
        Assert.Equal(4, runs);
        Assert.Equal(rootRow.Length * 4, leaves.Length);
    }

    private static HashSet<(int X, int Y)> ReadPixels(string[] rows)
    {
        var pixels = new HashSet<(int X, int Y)>();

        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                var cell = rows[y][x];

                if (cell is '█' or '▀')
                {
                    pixels.Add((x, y * 2));
                }

                if (cell is '█' or '▄')
                {
                    pixels.Add((x, y * 2 + 1));
                }
            }
        }

        return pixels;
    }

    private static List<List<(int X, int Y)>> FindComponents(HashSet<(int X, int Y)> pixels)
    {
        var components = new List<List<(int X, int Y)>>();
        (int X, int Y)[] directions = [(1, 0), (-1, 0), (0, 1), (0, -1)];

        while (pixels.Count > 0)
        {
            var first = pixels.First();
            var component = new List<(int X, int Y)> { first };
            pixels.Remove(first);

            for (var index = 0; index < component.Count; index++)
            {
                var pixel = component[index];

                foreach (var direction in directions)
                {
                    var neighbor = (pixel.X + direction.X, pixel.Y + direction.Y);

                    if (pixels.Remove(neighbor))
                    {
                        component.Add(neighbor);
                    }
                }
            }

            components.Add(component);
        }

        return components;
    }

    private static int CountRuns(int[] columns)
    {
        var runs = 1;

        for (var index = 1; index < columns.Length; index++)
        {
            if (columns[index] - columns[index - 1] > 1)
            {
                runs++;
            }
        }

        return runs;
    }
}
