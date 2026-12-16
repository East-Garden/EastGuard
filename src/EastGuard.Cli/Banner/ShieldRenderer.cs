namespace EastGuard.Cli.Banner;

internal static class ShieldRenderer
{
    public static int CalculateWidth(int height, double cellAspectRatio)
    {
        var targetWidth = height * cellAspectRatio * 0.8;
        var halfWidth = (int)Math.Round((targetWidth - 1) / 2, MidpointRounding.AwayFromZero);

        return 2 * halfWidth + 1;
    }

    public static string[] Draw(int width, int height, double aspectRatio)
    {
        var pixels = new bool[2 * height, width];
        DrawOutline(pixels);
        DrawTree(pixels, aspectRatio);

        return ToRows(pixels);
    }

    private static void DrawOutline(bool[,] pixels)
    {
        var height = pixels.GetLength(0);
        var width = pixels.GetLength(1);
        var half = width / 2;
        var compact = height <= 20;
        var sideThickness = compact ? 1 : 2;
        var taperStart = compact ? 0.70 : 0.64;
        var previous = half - 1;

        for (var row = 0; row < height; row++)
        {
            var y = (double)row / (height - 1);
            var inset = y < 0.20
                ? (1 - y / 0.20) * (half - 1)
                : Math.Pow(Math.Max(0, (y - taperStart) / (1 - taperStart)), 1.35) * (half - 1);
            var current = (int)Math.Round(inset);
            var first = Math.Min(current, previous);
            var last = Math.Min(half, Math.Max(current + sideThickness - 1, previous));

            for (var column = first; column <= last; column++)
            {
                pixels[row, column] = true;
                pixels[row, width - 1 - column] = true;
            }

            previous = current;
        }

        pixels[0, half] = true;
        pixels[height - 1, half] = true;
    }

    private static void DrawTree(bool[,] pixels, double aspectRatio)
    {
        var height = pixels.GetLength(0);
        var center = pixels.GetLength(1) / 2;
        var clearance = height <= 20 ? 3 : 5;
        var offset = Math.Clamp((int)Math.Round(center * 0.20), 1, (center - clearance) / 3);
        var maxNodeHeight = Math.Max(2, (int)Math.Round(height * 0.09));
        var radius = Math.Min(offset - 1, (int)Math.Floor(maxNodeHeight * aspectRatio / 4));
        var nodeWidth = 2 * radius + 1;
        var nodeHeight = Math.Clamp((int)Math.Round(2 * nodeWidth / aspectRatio), 1, maxNodeHeight);
        var root = (int)Math.Round(height * 0.29);
        var middle = (int)Math.Round(height * 0.50);
        var leaves = (int)Math.Round((height - 1) * 0.69);

        DrawFork(pixels, center, offset * 2, root, middle);
        DrawFork(pixels, center - offset * 2, offset, middle, leaves);
        DrawFork(pixels, center + offset * 2, offset, middle, leaves);

        DrawNode(pixels, root, center, radius, nodeHeight);
        DrawNode(pixels, middle, center - offset * 2, radius, nodeHeight);
        DrawNode(pixels, middle, center + offset * 2, radius, nodeHeight);

        for (var leaf = -3; leaf <= 3; leaf += 2)
        {
            DrawNode(pixels, leaves, center + leaf * offset, radius, nodeHeight);
        }
    }

    private static void DrawFork(bool[,] pixels, int center, int offset, int parent, int children)
    {
        var branch = (parent + children) / 2;

        for (var row = parent; row <= branch; row++)
        {
            pixels[row, center] = true;
        }

        for (var column = center - offset; column <= center + offset; column++)
        {
            pixels[branch, column] = true;
        }

        for (var row = branch; row <= children; row++)
        {
            pixels[row, center - offset] = true;
            pixels[row, center + offset] = true;
        }
    }

    private static void DrawNode(bool[,] pixels, int centerRow, int centerColumn, int radius, int height)
    {
        var top = centerRow - height / 2;

        for (var row = top; row < top + height; row++)
        {
            for (var column = centerColumn - radius; column <= centerColumn + radius; column++)
            {
                pixels[row, column] = true;
            }
        }
    }

    private static string[] ToRows(bool[,] pixels)
    {
        var rows = new string[pixels.GetLength(0) / 2];
        var cells = new char[pixels.GetLength(1)];

        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < cells.Length; column++)
            {
                cells[column] = (pixels[row * 2, column], pixels[row * 2 + 1, column]) switch
                {
                    (true, true) => '█',
                    (true, false) => '▀',
                    (false, true) => '▄',
                    _ => ' '
                };
            }

            rows[row] = new string(cells);
        }

        return rows;
    }
}
