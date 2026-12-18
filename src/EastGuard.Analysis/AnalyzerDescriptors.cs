using System.Collections.Immutable;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using Microsoft.CodeAnalysis;

namespace EastGuard.Analysis;

internal static class AnalyzerDescriptors
{
    public static ImmutableDictionary<string, DiagnosticDescriptor> ById { get; } = Load();

    private static ImmutableDictionary<string, DiagnosticDescriptor> Load()
    {
        using var stream = typeof(AnalyzerDescriptors).Assembly.GetManifestResourceStream("EastGuard.Rules.json")
            ?? throw new InvalidDataException("Missing EastGuard rule catalog.");
        var serializer = new DataContractJsonSerializer(typeof(Catalog));
        var catalog = (Catalog?)serializer.ReadObject(stream)
            ?? throw new InvalidDataException("Empty EastGuard rule catalog.");
        var descriptors = ImmutableDictionary.CreateBuilder<string, DiagnosticDescriptor>(StringComparer.Ordinal);

        foreach (var group in catalog.Groups.Concat(catalog.Experimental))
        {
            foreach (var check in group.Checks ?? [])
            {
                var existingWarning = string.CompareOrdinal(check.Id, "EG0010") <= 0;
                var review = check.ReviewOnly || group.ReviewOnly || group.Classification == "S";
                var severity = review && !existingWarning ? DiagnosticSeverity.Info : DiagnosticSeverity.Warning;
                var message = group.Status == "experimental" ? "{0}" : check.Message + "{0}";
                descriptors.Add(check.Id, new DiagnosticDescriptor(
                    check.Id, check.Message, $"{group.Ids.Single()} · {message}", "EastGuard",
                    severity, isEnabledByDefault: true, description: check.Reason));
            }
        }

        return descriptors.ToImmutable();
    }

    [DataContract]
    private sealed class Catalog
    {
        [DataMember(Name = "groups")]
        public Group[] Groups { get; set; } = [];

        [DataMember(Name = "experimental")]
        public Group[] Experimental { get; set; } = [];
    }

    [DataContract]
    private sealed class Group
    {
        [DataMember(Name = "ids")]
        public string[] Ids { get; set; } = [];

        [DataMember(Name = "classification")]
        public string Classification { get; set; } = "";

        [DataMember(Name = "status")]
        public string Status { get; set; } = "";

        [DataMember(Name = "reviewOnly")]
        public bool ReviewOnly { get; set; }

        [DataMember(Name = "checks")]
        public Check[]? Checks { get; set; }
    }

    [DataContract]
    private sealed class Check
    {
        [DataMember(Name = "id")]
        public string Id { get; set; } = "";

        [DataMember(Name = "reviewOnly")]
        public bool ReviewOnly { get; set; }

        [DataMember(Name = "message")]
        public string Message { get; set; } = "";

        [DataMember(Name = "reason")]
        public string Reason { get; set; } = "";
    }
}
