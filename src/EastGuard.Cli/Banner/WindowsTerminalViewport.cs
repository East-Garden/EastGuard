using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace EastGuard.Cli.Banner;

internal static class WindowsTerminalViewport
{
    private const int ProcessIdProperty = 30002;
    private const int ClassNameProperty = 30012;
    private const int TextPatternId = 10014;
    private const int RectangleSize = 4;
    private const string TerminalWindowClass = "CASCADIA_HOSTING_WINDOW_CLASS";
    private static readonly Guid AutomationClass = new("FF48DBA4-60EF-4201-AA87-54103EEF594E");
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(120);

    [SupportedOSPlatform("windows")]
    public static async Task<CellSize?> MeasureAsync(int columns, int rows, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return null;
        }

        var foregroundWindow = GetForegroundWindow();
        var className = new StringBuilder(64);

        if (foregroundWindow == 0
            || GetClassName(foregroundWindow, className, className.Capacity) == 0
            || !string.Equals(className.ToString(), TerminalWindowClass, StringComparison.Ordinal))
        {
            return null;
        }

        GetWindowThreadProcessId(foregroundWindow, out var processId);

        try
        {
            // A desktop provider may be busy. Keep its COM calls off the command thread.
            var measurement = Task.Run(() => Measure(foregroundWindow, processId, columns, rows), cancellationToken);

            return await measurement.WaitAsync(Timeout, cancellationToken);
        }
        catch (Exception exception) when (exception is TimeoutException or COMException or InvalidCastException)
        {
            return null;
        }
    }

    public static CellSize? FromVisibleRows(int columns, int rows, ReadOnlySpan<double> bounds)
    {
        if (columns <= 0 || rows < 2 || bounds.Length % RectangleSize != 0
            || bounds.Length / RectangleSize != rows)
        {
            return null;
        }

        var left = bounds[0];
        var top = bounds[1];
        var width = bounds[2];
        var lastTop = bounds[^(RectangleSize - 1)];
        var height = (lastTop - top + bounds[^1]) / rows;

        if (width < columns || height < 1 || !BannerOptions.IsSupportedAspectRatio(height * columns / width))
        {
            return null;
        }

        // The viewport should contain one full-width rectangle per console row.
        // The provider can round screen coordinates to the nearest pixel after DPI scaling.
        for (var index = 0; index < bounds.Length; index += RectangleSize)
        {
            var expectedTop = top + index / RectangleSize * height;

            if (!CloseTo(bounds[index], left) || !CloseTo(bounds[index + 1], expectedTop)
                || !CloseTo(bounds[index + 2], width) || !CloseTo(bounds[index + 3], height))
            {
                return null;
            }
        }

        return new CellSize(width / columns, height);
    }

    [SupportedOSPlatform("windows")]
    private static CellSize? Measure(nint window, uint processId, int columns, int rows)
    {
        var type = Type.GetTypeFromCLSID(AutomationClass, throwOnError: true);

        if (type == null || Activator.CreateInstance(type) is not IAutomation automation)
        {
            return null;
        }

        var focused = automation.GetFocusedElement();

        if (focused == null
            || focused.GetCurrentPropertyValue(ProcessIdProperty) is not int focusedProcessId
            || focusedProcessId != processId
            || focused.GetCurrentPropertyValue(ClassNameProperty) is not "TermControl"
            || focused.GetCurrentPattern(TextPatternId) is not ITextPattern text)
        {
            return null;
        }

        var ranges = text.GetVisibleRanges();

        if (ranges == null || ranges.GetLength() != 1)
        {
            return null;
        }

        var bounds = ranges.GetElement(0)?.GetBoundingRectangles();

        if (bounds == null || GetForegroundWindow() != window)
        {
            return null;
        }

        var currentFocus = automation.GetFocusedElement();

        if (!automation.CompareElements(focused, currentFocus))
        {
            return null;
        }

        return FromVisibleRows(columns, rows, bounds);
    }

    private static bool CloseTo(double value, double expected)
    {
        return Math.Abs(value - expected) <= 1;
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint window, StringBuilder className, int capacity);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);

    // The unused methods reserve their documented positions in the UIAutomationClient.h COM interfaces.
    [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAutomation
    {
        [return: MarshalAs(UnmanagedType.Bool)]
        bool CompareElements(IElement first, IElement? second);
        void CompareRuntimeIds();
        void GetRootElement();
        void ElementFromHandle();
        void ElementFromPoint();
        IElement? GetFocusedElement();
    }

    [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IElement
    {
        void SetFocus();
        void GetRuntimeId();
        void FindFirst();
        void FindAll();
        void FindFirstBuildCache();
        void FindAllBuildCache();
        void BuildUpdatedCache();
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValue(int propertyId);
        void GetCurrentPropertyValueEx();
        void GetCachedPropertyValue();
        void GetCachedPropertyValueEx();
        void GetCurrentPatternAs();
        void GetCachedPatternAs();
        [return: MarshalAs(UnmanagedType.IUnknown)]
        object? GetCurrentPattern(int patternId);
    }

    [ComImport, Guid("32EBA289-3583-42C9-9C59-3B6D9A1E9B6A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITextPattern
    {
        void RangeFromPoint();
        void RangeFromChild();
        void GetSelection();
        ITextRangeArray? GetVisibleRanges();
    }

    [ComImport, Guid("CE4AE76A-E717-4C98-81EA-47371D028EB6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITextRangeArray
    {
        int GetLength();
        ITextRange? GetElement(int index);
    }

    [ComImport, Guid("A543CC6A-F4AE-494B-8239-C814481187A8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ITextRange
    {
        void Clone();
        void Compare();
        void CompareEndpoints();
        void ExpandToEnclosingUnit();
        void FindAttribute();
        void FindText();
        void GetAttributeValue();
        [return: MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_R8)]
        double[]? GetBoundingRectangles();
    }
}
