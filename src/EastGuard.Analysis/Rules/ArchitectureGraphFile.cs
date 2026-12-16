using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis.Text;

namespace EastGuard.Analysis.Rules;

public static class ArchitectureGraphFile
{
    public const string Suffix = ".eastguard.graph.xml";

    public static string Write(ArchitectureGraph graph)
    {
        var root = new XElement("eastguardGraph", new XAttribute("version", "1"));

        foreach (var project in graph.Projects)
        {
            root.Add(new XElement("project",
                new XAttribute("path", project.Path),
                new XAttribute("name", project.Name),
                new XAttribute("framework", project.Framework ?? ""),
                new XAttribute("label", project.Label),
                new XAttribute("role", project.Role),
                project.References.Select(index => new XElement("reference", index))));
        }

        return root.ToString();
    }

    public static ArchitectureGraph? Read(SourceText text, CancellationToken cancellationToken)
    {
        try
        {
            using var input = new StringReader(text.ToString());
            using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            var root = XElement.Load(reader);

            if (root.Name != "eastguardGraph" || (string?)root.Attribute("version") != "1")
            {
                return null;
            }

            var entries = root.Elements("project").ToArray();
            var projects = new List<ArchitectureProject>(entries.Length);

            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = (string?)entry.Attribute("path");
                var name = (string?)entry.Attribute("name");
                var framework = (string?)entry.Attribute("framework");
                var label = (string?)entry.Attribute("label");
                var role = (string?)entry.Attribute("role");

                if (path == null || name == null || label == null ||
                    role is not ("presentation" or "application" or "other" or "startup"))
                {
                    return null;
                }

                var references = new List<int>();

                foreach (var reference in entry.Elements("reference"))
                {
                    if (!int.TryParse(reference.Value, out var index) || index < 0 || index >= entries.Length)
                    {
                        return null;
                    }

                    references.Add(index);
                }

                projects.Add(new ArchitectureProject(path, name, framework, label, role, references.ToArray()));
            }

            return new ArchitectureGraph(projects);
        }
        catch (XmlException)
        {
            return null;
        }
    }
}
