using System.Text;

namespace EastGuard.Cli.Banner;

internal static class BannerRenderer
{
    public static string Render(BannerLayout layout, double aspectRatio, ColorMode colorMode)
    {
        if (layout.Mode == BannerMode.Disabled)
        {
            return "";
        }

        var output = new StringBuilder();
        var color = new AnsiColor(output, colorMode);
        var wordmark = layout.Wordmark;

        if (wordmark == null)
        {
            AppendWordmark(color, WordmarkRenderer.Name, WordmarkRenderer.EastLength);
            AppendText(color, layout.VersionText, ColorGradient.Description);
            color.Reset();

            return output.ToString();
        }

        var full = layout.Mode == BannerMode.Full;
        var descriptionRow = wordmark.Rows.Length + 1;
        var versionRow = descriptionRow + 1;
        var attributionRow = versionRow + 2;
        var textHeight = (full ? attributionRow : versionRow) + 1;
        var shield = layout.ShieldWidth > 0
            ? ShieldRenderer.Draw(layout.ShieldWidth, layout.ShieldHeight, aspectRatio)
            : [];
        var textTop = Math.Max(0, (shield.Length - textHeight) / 2);
        var gap = full ? BannerLayout.FullGap : BannerLayout.CompactGap;

        for (var row = 0; row < Math.Max(shield.Length, textHeight); row++)
        {
            if (row > 0)
            {
                output.AppendLine();
            }

            var text = row - textTop;
            var showWordmark = text >= 0 && text < wordmark.Rows.Length;
            var showText = showWordmark || text == descriptionRow || text == versionRow
                || (full && text == attributionRow);

            if (shield.Length > 0)
            {
                var line = showText ? shield[row] : shield[row].TrimEnd();

                for (var column = 0; column < line.Length; column++)
                {
                    var shade = ColorGradient.At(column, layout.ShieldWidth);
                    color.Append(line[column], shade);
                }

                if (showText)
                {
                    output.Append(' ', gap);
                }
            }

            if (showWordmark)
            {
                AppendWordmark(color, wordmark.Rows[text].TrimEnd(), wordmark.GuardStart, wordmark.Width);
            }
            else if (text == descriptionRow)
            {
                AppendText(color, WordmarkRenderer.Description, ColorGradient.Description);
            }
            else if (text == versionRow)
            {
                AppendText(color, layout.VersionText, ColorGradient.Attribution);
            }
            else if (full && text == attributionRow)
            {
                AppendText(color, WordmarkRenderer.Attribution, ColorGradient.Attribution);
            }
        }

        color.Reset();

        return output.ToString();
    }

    private static void AppendWordmark(AnsiColor output, string text, int guardStart, int? bitmapWidth = null)
    {
        var guardWidth = (bitmapWidth ?? text.Length) - guardStart;

        for (var column = 0; column < text.Length; column++)
        {
            var color = column < guardStart ? ColorGradient.East : ColorGradient.At(column - guardStart, guardWidth);
            output.Append(text[column], color);
        }
    }

    private static void AppendText(AnsiColor output, string text, Rgb color)
    {
        foreach (var character in text)
        {
            output.Append(character, color);
        }
    }
}
