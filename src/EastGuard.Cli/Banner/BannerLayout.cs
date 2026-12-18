namespace EastGuard.Cli.Banner;

internal sealed record BannerLayout(BannerMode Mode, Wordmark? Wordmark = null, int ShieldWidth = 0, int ShieldHeight = 0)
{
    public const int FullGap = 4;
    public const int CompactGap = 3;
    public string VersionText { get; private init; } = "";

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

            if (wordmark.Width <= columns && wordmark.Rows.Length + 3 <= rows)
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

    public BannerLayout WithVersion(TerminalCapabilities terminal, string current, string? available)
    {
        var gap = Mode == BannerMode.Full ? FullGap : CompactGap;
        var indent = ShieldWidth > 0 ? ShieldWidth + gap : 0;
        var width = terminal.Columns - indent - 1;
        var version = $"v{current}";
        var shortNotice = available == null ? version : $"{version} -> v{available}";
        var prefix = "";

        if (Mode == BannerMode.Minimal)
        {
            var remaining = width - WordmarkRenderer.Name.Length - 1;
            var separateLine = terminal.Rows > 2 && remaining < shortNotice.Length;
            prefix = separateLine ? Environment.NewLine : " ";
            width = separateLine ? width : remaining;
        }

        var text = version;

        if (available != null)
        {
            string[] choices =
            [
                $"{version}  |  v{available} available  |  eastguard update",
                $"{version}  |  v{available} available",
                shortNotice
            ];
            text = choices.FirstOrDefault(choice => choice.Length <= width) ?? text;
        }

        return text.Length <= width ? this with { VersionText = prefix + text } : this;
    }
}
