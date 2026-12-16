namespace EastGuard.Cli.Banner;

internal static class ColorGradient
{
    public static Rgb East { get; } = new(244, 247, 250);
    public static Rgb Description { get; } = new(176, 190, 207);
    public static Rgb Attribution { get; } = new(45, 200, 181);
    private static Rgb Start { get; } = new(40, 125, 252);
    private static Rgb Middle { get; } = new(25, 188, 234);
    private static Rgb End { get; } = new(45, 206, 177);

    public static Rgb At(int column, int width)
    {
        var position = width > 1 ? (double)column / (width - 1) : 0;

        if (position <= 0.5)
        {
            return Interpolate(Start, Middle, position * 2);
        }

        return Interpolate(Middle, End, position * 2 - 1);
    }

    private static Rgb Interpolate(Rgb from, Rgb to, double position)
    {
        return new Rgb(
            (int)Math.Round(from.Red + (to.Red - from.Red) * position),
            (int)Math.Round(from.Green + (to.Green - from.Green) * position),
            (int)Math.Round(from.Blue + (to.Blue - from.Blue) * position));
    }
}

internal readonly record struct Rgb(int Red, int Green, int Blue);

