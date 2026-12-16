namespace EastGuard.Cli.Banner;

internal static class WordmarkRenderer
{
    public const string Description = "Roslyn-based C# code analysis";
    public const string Attribution = "by East Garden";
    public const string Name = "EastGuard";
    public const int EastLength = 4;
    public const int MinimumCompactWidth = 35;
    public const int CompactUnicodeHeight = (BitmapHeight + 1) / 2;
    public const double CompactReferenceAspectRatio = 2;
    private const int BitmapHeight = 5;
    private const double FullPixelWidthToHeight = 0.55;
    private const string Letters = "EASTGURD";
    private const string Word = "EASTGUARD";

    private static readonly string[] FullGlyphs =
    [
        "#####/##   /#### /##   /#####",
        " ### /## ##/#####/## ##/## ##",
        " ####/##   / ### /   ##/#### ",
        "######/  ##  /  ##  /  ##  /  ##  ",
        " ####/##   /## ##/## ##/ ####",
        "## ##/## ##/## ##/## ##/ ### ",
        "#### /## ##/#### /## ##/##  #",
        "#### /## ##/## ##/## ##/#### "
    ];

    private static readonly string[] CompactGlyphs =
    [
        "###/#  /## /#  /###",
        " # /# #/###/# #/# #",
        " ##/#  / # /  #/## ",
        "###/ # / # / # / # ",
        " ##/#  /# #/# #/ ##",
        "# #/# #/# #/# #/###",
        "## /# #/## /# #/# #",
        "## /# #/# #/# #/## "
    ];

    public static Wordmark Draw(bool compact, bool unicode, double cellAspectRatio)
    {
        var glyphs = compact ? CompactGlyphs : FullGlyphs;
        // Compact pixels occupy half a row. Full glyphs are drawn with narrower pixels than their row height.
        var pixelRatio = compact ? cellAspectRatio / CompactReferenceAspectRatio : cellAspectRatio * FullPixelWidthToHeight;
        var horizontalScale = Math.Max(1, pixelRatio);
        const string spacing = " ";
        var rows = new string[BitmapHeight];
        var glyphRows = Word
            .Select(letter => ScaleGlyph(glyphs[Letters.IndexOf(letter)], horizontalScale))
            .ToArray();
        var guardStart = glyphRows.Take(EastLength)
            .Sum(letter => letter[0].Length + spacing.Length);

        for (var row = 0; row < rows.Length; row++)
        {
            var line = glyphRows.Select(letter => letter[row]);
            rows[row] = string.Join(spacing, line);
        }

        if (unicode)
        {
            rows = compact ? PackHalfBlocks(rows) : rows
                .Select(row => row.Replace('#', '█'))
                .ToArray();
        }

        return new Wordmark(rows, guardStart);
    }

    private static string[] ScaleGlyph(string glyph, double scale)
    {
        var rows = glyph.Split('/');
        var originalWidth = rows[0].Length;
        var width = (int)Math.Round(originalWidth * scale, MidpointRounding.AwayFromZero);

        if (width == originalWidth)
        {
            return rows;
        }

        var cells = new char[width];

        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < width; column++)
            {
                var source = (int)((column + 0.5) * originalWidth / width);
                cells[column] = rows[row][source];
            }

            rows[row] = new string(cells);
        }

        return rows;
    }

    private static string[] PackHalfBlocks(string[] bitmap)
    {
        var rows = new string[CompactUnicodeHeight];
        var cells = new char[bitmap[0].Length];

        for (var row = 0; row < rows.Length; row++)
        {
            var top = bitmap[row * 2];
            var bottom = row * 2 + 1 < bitmap.Length ? bitmap[row * 2 + 1] : null;

            for (var column = 0; column < cells.Length; column++)
            {
                cells[column] = (top[column] == '#', bottom?[column] == '#') switch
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

internal sealed record Wordmark(string[] Rows, int GuardStart)
{
    public int Width => Rows[0].Length;
}
