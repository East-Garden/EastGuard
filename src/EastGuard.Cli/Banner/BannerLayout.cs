namespace EastGuard.Cli.Banner;

internal sealed record BannerLayout(BannerMode Mode, Wordmark? Wordmark = null, int ShieldWidth = 0, int ShieldHeight = 0)
{
    public const int FullGap = 4;
    public const int CompactGap = 3;

    public static BannerLayout Select(BannerMode mode, TerminalCapabilities terminal, double aspectRatio)
    {
        // Writing in the last column can trigger autowrap. Leave one row for the command to start.
        var columns = terminal.Columns - 1;
        var rows = terminal.Rows - 1;

        if (mode == BannerMode.Disabled || columns < WordmarkRenderer.Name.Length || rows < 1)
        {
            return new BannerLayout(BannerMode.Disabled);
        }

        if (mode is BannerMode.Auto or BannerMode.Full && terminal.Unicode && rows >= 16)
        {
            var wordmark = WordmarkRenderer.Draw(compact: false, unicode: true, aspectRatio);
            var shieldWidth = ShieldRenderer.CalculateWidth(16, aspectRatio);

            if (shieldWidth >= 17 && shieldWidth + FullGap + wordmark.Width <= columns)
            {
                return new BannerLayout(BannerMode.Full, wordmark, shieldWidth, ShieldHeight: 16);
            }
        }

        if (mode != BannerMode.Minimal)
        {
            var wordmark = WordmarkRenderer.Draw(compact: true, terminal.Unicode, aspectRatio);

            if (wordmark.Width > columns && aspectRatio > WordmarkRenderer.CompactReferenceAspectRatio)
            {
                wordmark = WordmarkRenderer.Draw(
                    compact: true, terminal.Unicode, WordmarkRenderer.CompactReferenceAspectRatio);
            }

            if (wordmark.Width <= columns && wordmark.Rows.Length + 2 <= rows)
            {
                var shieldWidth = ShieldRenderer.CalculateWidth(10, aspectRatio);

                if (terminal.Unicode && rows >= 10 && shieldWidth >= 17
                    && shieldWidth + CompactGap + wordmark.Width <= columns)
                {
                    return new BannerLayout(BannerMode.Compact, wordmark, shieldWidth, ShieldHeight: 10);
                }

                return new BannerLayout(BannerMode.Compact, wordmark);
            }
        }

        return new BannerLayout(BannerMode.Minimal);
    }
}
