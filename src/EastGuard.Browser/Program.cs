using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EastGuard.Browser;

[SupportedOSPlatform("browser")]
public static partial class Program
{
    public static void Main()
    {
    }

    [JSExport]
    public static string Analyze(string source, string fileName)
    {
        var report = SingleFileReport.Analyze(source, fileName);

        return JsonSerializer.Serialize(report, ReportContext.Default.SingleFileReport);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SingleFileReport))]
internal partial class ReportContext : JsonSerializerContext;
