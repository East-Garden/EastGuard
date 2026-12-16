using System.Runtime.InteropServices;

namespace EastGuard.Cli.Banner;

internal sealed class WindowsTerminal(nint output)
{
    private const int StandardInput = -10;
    private const int StandardOutput = -11;
    private const uint ProcessedOutput = 0x0001;
    private const uint VirtualTerminalProcessing = 0x0004;
    private const uint VirtualTerminalInput = 0x0200;

    public static WindowsTerminal? Open()
    {
        var handle = GetStdHandle(StandardOutput);

        return GetConsoleMode(handle, out _) ? new WindowsTerminal(handle) : null;
    }

    public async Task<CellSize?> GetCellSizeAsync(
        bool windowsTerminalSession, int columns, int rows, CancellationToken cancellationToken)
    {
        var window = GetConsoleWindow();

        if (window != 0 && IsWindowVisible(window))
        {
            // ConPTY's hidden window has an unrelated host font.
            if (GetCurrentConsoleFont(output, false, out var font) && font.Width > 0 && font.Height > 0)
            {
                return new CellSize(font.Width, font.Height);
            }

            return null;
        }

        if (!OperatingSystem.IsWindows() || !windowsTerminalSession || cancellationToken.IsCancellationRequested)
        {
            return null;
        }

        // Windows Terminal can report Sixel dimensions over XTWINOPS. Use its visible grid when possible.
        var viewportSize = await WindowsTerminalViewport.MeasureAsync(columns, rows, cancellationToken);

        if (viewportSize != null)
        {
            return viewportSize;
        }

        var response = await ProbeCellSizeAsync(cancellationToken);

        if (response is { } size && BannerOptions.IsSupportedAspectRatio(size.AspectRatio))
        {
            return size;
        }

        return null;
    }

    public void WriteBanner(BannerLayout layout, double aspectRatio, ColorMode color)
    {
        var banner = BannerRenderer.Render(layout, aspectRatio, color) + Environment.NewLine;

        if (!Write(banner, color != ColorMode.Monochrome) && color != ColorMode.Monochrome)
        {
            var plain = BannerRenderer.Render(layout, aspectRatio, ColorMode.Monochrome);
            Write(plain + Environment.NewLine, enableAnsi: false);
        }
    }

    private async Task<CellSize?> ProbeCellSizeAsync(CancellationToken cancellationToken)
    {
        var inputHandle = GetStdHandle(StandardInput);
        var input = new WindowsCellSizeResponse(inputHandle);

        if (!GetConsoleMode(inputHandle, out var originalMode) || !input.CanProbe())
        {
            return null;
        }

        // ConPTY can translate VT input into ordinary key events unless VT input is enabled.
        var vtMode = originalMode | VirtualTerminalInput;

        if (vtMode != originalMode && !SetConsoleMode(inputHandle, vtMode))
        {
            return null;
        }

        try
        {
            if (!Write(CellSizeProbe.Query, enableAnsi: true))
            {
                return null;
            }

            var response = await CellSizeProbe.WaitForResponseAsync(input, TimeProvider.System, cancellationToken);

            // Current Windows Terminal releases can return virtual Sixel dimensions.
            return response is { Width: 9 or 10, Height: 20 } ? null : response;
        }
        finally
        {
            if (vtMode != originalMode)
            {
                SetConsoleMode(inputHandle, originalMode);
            }
        }
    }

    private bool Write(string text, bool enableAnsi)
    {
        if (!enableAnsi)
        {
            return WriteConsole(output, text, (uint)text.Length, out _, 0);
        }

        if (!GetConsoleMode(output, out var originalMode))
        {
            return false;
        }

        var ansiMode = originalMode | ProcessedOutput | VirtualTerminalProcessing;

        if (ansiMode != originalMode && !SetConsoleMode(output, ansiMode))
        {
            return false;
        }

        try
        {
            // Write UTF-16 directly to the console without changing the shell's output code page.
            return WriteConsole(output, text, (uint)text.Length, out _, 0);
        }
        finally
        {
            if (ansiMode != originalMode)
            {
                SetConsoleMode(output, originalMode);
            }
        }
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32.dll")]
    private static extern nint GetConsoleWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint window);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCurrentConsoleFont(
        nint consoleHandle, [MarshalAs(UnmanagedType.Bool)] bool maximumWindow, out ConsoleFontInfo font);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetConsoleMode(nint consoleHandle, out uint mode);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetConsoleMode(nint consoleHandle, uint mode);

    [DllImport("kernel32.dll", EntryPoint = "WriteConsoleW", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WriteConsole(nint consoleHandle, string text, uint length, out uint written, nint reserved);

    [StructLayout(LayoutKind.Sequential)]
    private struct ConsoleFontInfo
    {
        public uint Index;
        public short Width;
        public short Height;
    }
}
