namespace EastGuard.Cli;

internal sealed class ProgressLine(TextWriter output)
{
    private const string Frames = @"|/-\";
    private int _frame;
    private int _length;

    public void Draw(string message, int columns)
    {
        if (columns < 2)
        {
            return;
        }

        var text = $"{Frames[_frame]} {message}";
        _frame = (_frame + 1) % Frames.Length;

        // Leave the last cell empty so the next update stays on this row.
        var available = columns - 1;
        var length = Math.Min(text.Length, available);
        var previousLength = Math.Min(_length, available);
        output.Write("\r" + text[..length].PadRight(previousLength));
        _length = length;
    }

    public void Clear(int columns)
    {
        if (_length > 0)
        {
            var available = Math.Max(0, columns - 1);
            var width = Math.Min(_length, available);
            output.Write("\r" + new string(' ', width) + "\r");
            _length = 0;
        }
    }
}
