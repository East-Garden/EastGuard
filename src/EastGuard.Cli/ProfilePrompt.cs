namespace EastGuard.Cli;

internal sealed record ProfilePrompt(TextReader Input, TextWriter Output)
{
    public static ProfilePrompt? ForConsole()
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected || Console.IsErrorRedirected ||
            Environment.GetEnvironmentVariable("TERM") == "dumb" ||
            Environment.GetEnvironmentVariable("CI") is not (null or "" or "0" or "false"))
        {
            return null;
        }

        return new ProfilePrompt(Console.In, Console.Error);
    }

    public async Task<bool> ConfirmAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Output.WriteLine($"Create a project roles profile for ARK-02 at {path}? [y/N]");
        await Output.FlushAsync(cancellationToken);
        var response = await Task.Run(() => Input.ReadLine(), cancellationToken).WaitAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var answer = response?.Trim();

        return string.Equals(answer, "y", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(answer, "yes", StringComparison.OrdinalIgnoreCase);
    }
}
