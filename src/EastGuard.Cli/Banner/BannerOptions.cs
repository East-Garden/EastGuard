using System.Globalization;

namespace EastGuard.Cli.Banner;

internal sealed record BannerOptions(BannerMode Mode = BannerMode.Auto, double? AspectRatio = null, bool NoColor = false)
{
    public const string AspectRatioVariable = "EASTGUARD_BANNER_ASPECT_RATIO";

    public static BannerOptions Parse(IReadOnlyDictionary<string, string> values)
    {
        var mode = values.GetValueOrDefault("--banner-mode") switch
        {
            null or "auto" => BannerMode.Auto,
            "full" => BannerMode.Full,
            "compact" => BannerMode.Compact,
            "minimal" => BannerMode.Minimal,
            _ => throw new ArgumentException("Choose auto, full, compact or minimal for --banner-mode.")
        };

        double? aspectRatio = null;

        if (values.TryGetValue("--banner-aspect-ratio", out var value))
        {
            aspectRatio = ParseAspectRatio(value);

            if (aspectRatio == null)
            {
                throw new ArgumentException("Set --banner-aspect-ratio to a number between 0.5 and 8, such as 2.2.");
            }
        }

        if (values.ContainsKey("--no-banner"))
        {
            mode = BannerMode.Disabled;
        }

        return new BannerOptions(mode, aspectRatio, values.ContainsKey("--no-color"));
    }

    public double? GetConfiguredAspectRatio(string? setting)
    {
        return AspectRatio ?? ParseAspectRatio(setting);
    }

    public static bool IsSupportedAspectRatio(double value)
    {
        return value is >= 0.5 and <= 8;
    }

    private static double? ParseAspectRatio(string? value)
    {
        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var ratio)
            && IsSupportedAspectRatio(ratio)
            ? ratio
            : null;
    }
}

internal enum BannerMode
{
    Auto,
    Full,
    Compact,
    Minimal,
    Disabled
}
