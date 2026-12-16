using System.Text;

namespace EastGuard.Cli.Banner;

internal sealed class AnsiColor(StringBuilder output, ColorMode mode)
{
    private static readonly int[] CubeLevels = [0, 95, 135, 175, 215, 255];

    private static readonly Rgb[] BasicPalette =
    [
        new(0, 0, 0), new(128, 0, 0), new(0, 128, 0), new(128, 128, 0),
        new(0, 0, 128), new(128, 0, 128), new(0, 128, 128), new(192, 192, 192),
        new(128, 128, 128), new(255, 0, 0), new(0, 255, 0), new(255, 255, 0),
        new(0, 0, 255), new(255, 0, 255), new(0, 255, 255), new(255, 255, 255)
    ];

    private readonly Dictionary<Rgb, string> _codes = new();
    private string? _currentCode;

    public void Append(char character, Rgb color)
    {
        if (character != ' ' && mode != ColorMode.Monochrome)
        {
            if (!_codes.TryGetValue(color, out var code))
            {
                code = GetCode(color, mode);
                _codes.Add(color, code);
            }

            if (code != _currentCode)
            {
                output.Append(code);
                _currentCode = code;
            }
        }

        output.Append(character);
    }

    public void Reset()
    {
        if (_currentCode != null)
        {
            output.Append("\u001b[39m");
            _currentCode = null;
        }
    }

    private static string GetCode(Rgb color, ColorMode mode)
    {
        if (mode == ColorMode.TrueColor)
        {
            return $"\u001b[38;2;{color.Red};{color.Green};{color.Blue}m";
        }

        if (mode == ColorMode.Indexed256)
        {
            return $"\u001b[38;5;{FindIndexedColor(color)}m";
        }

        var closest = 0;

        for (var index = 1; index < BasicPalette.Length; index++)
        {
            if (Distance(color, BasicPalette[index]) < Distance(color, BasicPalette[closest]))
            {
                closest = index;
            }
        }

        var code = closest < 8 ? 30 + closest : 90 + closest - 8;

        return $"\u001b[{code}m";
    }

    private static int FindIndexedColor(Rgb color)
    {
        var red = NearestCubeLevel(color.Red);
        var green = NearestCubeLevel(color.Green);
        var blue = NearestCubeLevel(color.Blue);
        var cube = new Rgb(CubeLevels[red], CubeLevels[green], CubeLevels[blue]);
        var gray = Math.Clamp((int)Math.Round(((color.Red + color.Green + color.Blue) / 3.0 - 8) / 10), 0, 23);
        var grayValue = 8 + gray * 10;

        return Distance(color, new Rgb(grayValue, grayValue, grayValue)) < Distance(color, cube)
            ? 232 + gray
            : 16 + 36 * red + 6 * green + blue;
    }

    private static int NearestCubeLevel(int component)
    {
        var closest = 0;

        for (var index = 1; index < CubeLevels.Length; index++)
        {
            if (Math.Abs(component - CubeLevels[index]) < Math.Abs(component - CubeLevels[closest]))
            {
                closest = index;
            }
        }

        return closest;
    }

    private static int Distance(Rgb first, Rgb second)
    {
        var red = first.Red - second.Red;
        var green = first.Green - second.Green;
        var blue = first.Blue - second.Blue;

        return red * red + green * green + blue * blue;
    }
}

internal enum ColorMode
{
    Monochrome,
    Basic16,
    Indexed256,
    TrueColor
}
