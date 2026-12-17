using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace EastGuard.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LayoutFixProvider)), Shared]
public sealed class LayoutFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(
            "EG0003", "EG0004", "EG0005", "EG0006", "EG0008", "EG0009", "EG0010",
            "EG0264", "EG0306", "EG0313", "EG0314", "EG0316", "EG0317", "EG0318", "EG0320", "EG0322");

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            if (await FixSite.CreateAsync(context, diagnostic) is { } site)
            {
                await site.RegisterLayoutAsync();
            }
        }
    }
}
