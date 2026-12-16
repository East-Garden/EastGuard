using System.Globalization;

namespace EastGuard.Cli.Banner;

internal readonly record struct CellSize(double Width, double Height)
{
    public static CellSize Fallback { get; } = new(9, 20);
    public static CellSize WindowsTerminalEstimate { get; } = new(8, 21);
    public double AspectRatio => Height / Width;

    public static CellSize? FromWindow(int columns, int rows, int width, int height)
    {
        if (columns <= 0 || rows <= 0 || width < columns || height < rows)
        {
            return null;
        }

        return new CellSize((double)width / columns, (double)height / rows);
    }

    public static CellSize? ParseResponse(ReadOnlySpan<char> response)
    {
        const string prefix = "\u001b[6;";

        if (!response.StartsWith(prefix, StringComparison.Ordinal) || response[^1] != 't')
        {
            return null;
        }

        var dimensions = response[prefix.Length..^1];
        var separator = dimensions.IndexOf(';');

        if (separator < 0
            || !ushort.TryParse(dimensions[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var height)
            || !ushort.TryParse(dimensions[(separator + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            || height == 0 || width == 0)
        {
            return null;
        }

        return new CellSize(width, height);
    }
}
