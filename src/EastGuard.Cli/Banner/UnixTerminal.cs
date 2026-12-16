using System.Runtime.InteropServices;

namespace EastGuard.Cli.Banner;

internal static class UnixTerminal
{
    public static CellSize? GetCellSize()
    {
        // A shared tty cannot peek at a reply without dequeuing potentially unrelated input.
        // Use the size already reported by the host or PTY when it supplies pixel dimensions.
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
        {
            return null;
        }

        try
        {
            // The .NET 10 native shim calls TIOCGWINSZ with the platform's variadic ABI,
            // which differs for Apple Silicon. Preserve all four fields from struct winsize.
            return GetWindowSize(1, out var dimensions) == 0
                ? CellSize.FromWindow(dimensions.Columns, dimensions.Rows, dimensions.Width, dimensions.Height)
                : null;
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_GetWindowSize")]
    private static extern int GetWindowSize(nint fileDescriptor, out WindowSize result);

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowSize
    {
        public ushort Rows;
        public ushort Columns;
        public ushort Width;
        public ushort Height;
    }
}
