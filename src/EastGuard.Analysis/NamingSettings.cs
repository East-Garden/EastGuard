using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace EastGuard.Analysis;

/// <summary>Interpret values supplied by the host. The analyzer never opens configuration files itself.</summary>
public static class NamingSettings
{
    public const string EnvironmentKey = "EASTGUARD_EXPERIMENTAL_NAMING";
    public const string FileName = ".egconfig";

    public static bool? ParseSwitch(string value) => value.Trim().ToLowerInvariant() switch
    {
        "true" or "1" => true,
        "false" or "0" => false,
        _ => null
    };

    public static bool? ReadConfig(string json)
    {
        if (!json.TrimStart().StartsWith("{", StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            // Use the host runtime's JSON reader to keep the analyzer package self-contained.
            var settings = new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true };
            var serializer = new DataContractJsonSerializer(typeof(Dictionary<string, object>), settings);
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var values = (Dictionary<string, object>?)serializer.ReadObject(stream);

            if (values == null || values.Keys.Any(key => key != "experimentalNaming"))
            {
                return null;
            }

            if (!values.TryGetValue("experimentalNaming", out var value))
            {
                return false;
            }

            return value is bool enabled ? enabled : null;
        }
        catch (Exception exception) when (exception is SerializationException or ArgumentException or FormatException)
        {
            return null;
        }
    }
}
