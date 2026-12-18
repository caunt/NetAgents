using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NetAgents.Analyzers.Readability;

namespace NetAgents.Analyzers.CodeFixes.Readability;

/// <summary>
/// Writes an interpolated string alone where <c>string.Create(CultureInfo.InvariantCulture, …)</c> cannot change what
/// it prints.
/// </summary>
/// <remarks>
/// The string keeps every hole as written and takes the call's place, and is offered only while the analyzer's check
/// still holds against the current text and the string keeps every binding by itself. Fix All checks the reported calls
/// again on each pass, those of one anchor together, as the analyzer does, and writes a call inside another in a later
/// pass, since a string is taken from its call as written.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InvariantInterpolationCodeFixProvider))]
[Shared]
public sealed class InvariantInterpolationCodeFixProvider : CodeFixProvider
{
    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [InvariantInterpolation.RuleIdentifier];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider()
    {
        return FixAllProvider.Create(static async (context, document, diagnostics) => await UnwrapAll(document,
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

        SpeculativeBinding.Checks<InvocationExpressionSyntax> checks = InvariantInterpolation.CreateChecks();

        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not InvocationExpressionSyntax call)
                continue;

            ExpressionSyntax? text = checks.GetRewriteAlone(call, model, context.CancellationToken);

            if (text is null)
                continue;

            context.RegisterCodeFix(CodeAction.Create(title: "Write the string without string.Create",
                    cancellationToken => Task.FromResult(context.Document.WithSyntaxRoot(root.ReplaceNode(call, text))),
                    nameof(InvariantInterpolationCodeFixProvider)),
                diagnostic);
        }
    }

    // Writes the string of every reported call that still passes the check, outermost first, until none is left.
    private static async Task<Document> UnwrapAll(Document document, ImmutableArray<Diagnostic> diagnostics, CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);

        if (root is null)
            return document;

        InvocationExpressionSyntax[] reported = [.. diagnostics.Select(diagnostic => root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true))
            .OfType<InvocationExpressionSyntax>()];

        Document unwrapping = document.WithSyntaxRoot(root.TrackNodes(reported));
        bool changed = true;

        while (changed)
        {
            Document? next = await UnwrapOutermost(unwrapping, reported, cancellationToken)
                .ConfigureAwait(continueOnCapturedContext: false);

            changed = next is not null;
            unwrapping = next ?? unwrapping;
        }

        return unwrapping;
    }

    // Writes the strings of the reported calls that pass the check and sit inside no other such call, or returns
    // nothing when there is none.
    private static async Task<Document?> UnwrapOutermost(Document document, InvocationExpressionSyntax[] reported, CancellationToken cancellationToken)
    {
        SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);

        SemanticModel? model = await document.GetSemanticModelAsync(cancellationToken)
            .ConfigureAwait(continueOnCapturedContext: false);

        if (root is null || model is null)
            return null;

        SpeculativeBinding.Checks<InvocationExpressionSyntax> checks = InvariantInterpolation.CreateChecks();
        Dictionary<SyntaxNode, ExpressionSyntax> unwrapped = [];

        foreach (InvocationExpressionSyntax call in root.GetCurrentNodes(reported))
        {
            ExpressionSyntax? text = checks.GetRewrite(call, model, cancellationToken);

            if (text is not null)
                unwrapped[call] = text;
        }

        SyntaxNode[] outermost = [.. unwrapped.Keys
            .Where(call => !unwrapped.Keys.Any(other => other != call && other.Span.Contains(call.Span)))];

        return outermost.Length == 0
            ? null
            : document.WithSyntaxRoot(root.ReplaceNodes(outermost, (original, rewritten) => unwrapped[original]));
    }
}
