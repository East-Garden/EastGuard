using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace EastGuard.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ReviewFixProvider)), Shared]
public sealed class ReviewFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(
            "EG0001", "EG0007", "EG0106", "EG0115", "EG0116", "EG0119", "EG0120", "EG0341", "EG0124", "EG0125",
            "EG0128", "EG0129", "EG0130", "EG0131", "EG0132", "EG0138", "EG0139", "EG0140", "EG0141",
            "EG0142", "EG0146", "EG0150", "EG0154",
            "EG0164", "EG0178", "EG0180", "EG0183", "EG0184", "EG0185",
            "EG0187", "EG0188", "EG0190", "EG0192", "EG0204",
            "EG0230", "EG0265", "EG0308", "EG0309", "EG0323", "EG0324", "EG0329", "EG0330",
            "EG0332", "EG0338", "EG0340");

    // Contract, naming and behavior changes need individual review.
    public override FixAllProvider? GetFixAllProvider() => null;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        foreach (var diagnostic in context.Diagnostics)
        {
            if (await FixSite.CreateAsync(context, diagnostic) is { } site &&
                await context.Document.GetSemanticModelAsync(context.CancellationToken) is { } model)
            {
                await site.RegisterReviewAsync(model);
            }
        }
    }
}
