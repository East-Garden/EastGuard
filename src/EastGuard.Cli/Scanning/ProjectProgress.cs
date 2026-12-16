namespace EastGuard.Cli.Scanning;

internal sealed class ProjectProgress(IProgress<string> progress, int current, int total)
{
    public void Preparing()
    {
        progress.Report($"Preparing project {current}/{total}...");
    }

    public void Compiling()
    {
        progress.Report($"Compiling project {current}/{total}...");
    }

    public void CheckingDocuments(int currentDocument, int totalDocuments)
    {
        progress.Report($"Project {current}/{total} - Checking document {currentDocument}/{totalDocuments}...");
    }
}
