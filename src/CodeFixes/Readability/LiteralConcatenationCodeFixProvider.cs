using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NetAgents.Analyzers.Readability;

namespace NetAgents.Analyzers.CodeFixes.Readability;

/// <summary>
/// Writes string literals and interpolated strings joined with <c>+</c> on one line as one string.
/// </summary>
/// <remarks>
/// The merged string keeps every escape and hole as written, and is offered only while the analyzer's check still holds
/// against the current text and the merge keeps every binding by itself. Fix All writes every reported merge at once,
/// since the analyzer reports the merges of an anchor only while they convert alike together: a merge in a hole of
/// another first, and the merge around it from its pieces as they then stand. The checks are kept per compilation, so
/// each anchor is checked once.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LiteralConcatenationCodeFixProvider))]
[Shared]
public sealed class LiteralConcatenationCodeFixProvider : CodeFixProvider
{
    private static readonly ConditionalWeakTable<Compilation, SpeculativeBinding.Checks<BinaryExpressionSyntax>> Checks = new();

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [LiteralConcatenation.RuleIdentifier];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider()
    {
        return FixAllProvider.Create(static async (context, document, diagnostics) => await MergeAll(document,
                diagnostics,
                context.CancellationToken).ConfigureAwait(continueOnCapturedContext: false),
            supportedFixAllScopes: [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution, FixAllScope.ContainingMember, FixAllScope.ContainingType]);
    }

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root = await context.Document
            .GetSyntaxRootAsync(context.CancellationToken)
            .ConfigureAwait(continueOnCapturedContext: false);

        SemanticModel? model = await context.Document
            .GetSemanticModelAsync(context.CancellationToken)
            .ConfigureAwait(continueOnCapturedContext: false);

        if (root is null || model is null)
            return;

        SpeculativeBinding.Checks<BinaryExpressionSyntax> checks = Checks.GetValue(model.Compilation,
            static compilation => LiteralConcatenation.CreateChecks());

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not BinaryExpressionSyntax addition)
                continue;

            ExpressionSyntax? merged = LiteralConcatenation.GetMergedAlone(addition, model, checks, context.CancellationToken);

            if (merged is null)
                continue;

            context.RegisterCodeFix(CodeAction.Create(title: "Write the strings as one",
                    cancellationToken => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(addition, merged))),
                    nameof(LiteralConcatenationCodeFixProvider)),
                diagnostic);
        }
    }

    // Writes every reported run the check still makes as one string, all at once. ReplaceNodes hands each run over with
    // the runs in its holes already merged, so it is merged from its pieces as they then stand.
    private static async Task<Document> MergeAll(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);

        SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(continueOnCapturedContext: false);

        if (root is null || model is null)
            return document;

        SpeculativeBinding.Checks<BinaryExpressionSyntax> checks = Checks.GetValue(model.Compilation,
            static compilation => LiteralConcatenation.CreateChecks());

        BinaryExpressionSyntax[] runs = [.. diagnostics.Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true))
            .OfType<BinaryExpressionSyntax>()
            .Where(run => LiteralConcatenation.GetMerged(run, model, checks, cancellationToken) is not null)];

        return runs.Length == 0
            ? document
            : document.WithSyntaxRoot(root.ReplaceNodes(runs, static (original, merged) => LiteralConcatenation.Remerge(merged)));
    }
}
