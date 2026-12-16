using System.Runtime.InteropServices;

namespace EastGuard.Cli.Banner;

internal sealed class WindowsCellSizeResponse(nint input) : ICellSizeResponse
{
    private const string Prefix = "\u001b[6;";
    private const int MaxReplyLength = 16;
    private const ushort KeyEvent = 1;
    private const ushort LeaveInQueue = 0x0001;
    private const ushort NoWait = 0x0002;
    private readonly InputRecord[] _records = new InputRecord[MaxReplyLength];

    public bool CanProbe()
    {
        try
        {
            return ReadConsoleInput(input, _records, 1, out var count, LeaveInQueue | NoWait) && count == 0;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    public bool TryRead(out CellSize? result)
    {
        result = null;

        if (!ReadConsoleInput(input, _records, _records.Length, out var count, LeaveInQueue | NoWait))
        {
            return true;
        }

        Span<char> reply = stackalloc char[MaxReplyLength];

        for (var index = 0; index < count; index++)
        {
            var record = _records[index];
            var character = (char)record.Character;

            if (!record.IsSyntheticKey || !IsReplyCharacter(index, character))
            {
                return true;
            }

            reply[index] = character;

            if (character != 't')
            {
                continue;
            }

            var size = CellSize.ParseResponse(reply[..(index + 1)]);

            if (size != null
                && ReadConsoleInput(input, _records, index + 1, out var removed, NoWait)
                && removed == index + 1)
            {
                result = size;
            }

            return true;
        }

        return count == _records.Length;
    }

    private static bool IsReplyCharacter(int index, char character)
    {
        if (index < Prefix.Length)
        {
            return character == Prefix[index];
        }

        return char.IsAsciiDigit(character) || character is ';' or 't';
    }

    [DllImport("kernel32.dll", EntryPoint = "ReadConsoleInputExW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadConsoleInput(
        nint handle, [Out] InputRecord[] records, int capacity, out int count, ushort flags);

    [StructLayout(LayoutKind.Explicit, Size = 20)]
    private struct InputRecord
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(4)] public int KeyDown;
        [FieldOffset(8)] public ushort RepeatCount;
        [FieldOffset(10)] public ushort VirtualKey;
        [FieldOffset(12)] public ushort ScanCode;
        [FieldOffset(14)] public ushort Character;
        [FieldOffset(16)] public uint ControlState;

        public readonly bool IsSyntheticKey => Type == KeyEvent && KeyDown != 0
            && RepeatCount == 1 && VirtualKey == 0 && ScanCode == 0 && ControlState == 0;
    }
}
