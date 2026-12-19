using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace NetAgents.Analyzers.Readability;

/// <summary>
/// Finds string literals and interpolated strings joined with <c>+</c> on one line, which one string writes directly.
/// </summary>
/// <remarks>
/// <para>
/// <c>$"{name}{Environment.NewLine}" + $"Usage: {usage}"</c> becomes <c>$"{name}{Environment.NewLine}Usage: {usage}"</c>,
/// and <c>"first " + "second"</c> becomes <c>"first second"</c>. Only plain <c>"…"</c> and <c>$"…"</c> strings merge;
/// verbatim, raw, and UTF-8 strings are left alone, and so are pieces split over lines, which their author laid out on
/// purpose. A merge is made only when the merged text reads back as the same pieces of text and the same holes, so an
/// escape such as <c>\x1</c> never runs into the text after it.
/// </para>
/// <para>
/// An interpolated string converts where a string does not: to an interpolated string handler, alone or as an addition
/// of nothing but interpolated strings, and to <c>IFormattable</c>. A method, a constructor, an indexer, or an operator
/// a merged string is passed to, directly or as what a lambda returns, may then be another one, or none where the call
/// becomes ambiguous, and a handler type that also converts from a string takes it through the handler's own conversion
/// instead. So the merged string must leave every expression around it converting to the same type, the same way, as
/// before and every call around it bound, together with the other strings merged in the same anchor: the node the
/// compiler binds again on its own around it. A merged argument of anything but a method call or a construction written
/// out with its type is left alone.
/// </para>
/// </remarks>
internal static class LiteralConcatenation
{
    public const string RuleIdentifier = "NETAGENTS0050";

    // The merges the rule makes, those of one anchor checked together, once per compilation.
    public static SpeculativeBinding.Checks<BinaryExpressionSyntax> CreateChecks()
    {
        return new(GetInterpolatedMerge);
    }

    // The one string the run of pieces ending at this addition becomes, or nothing when it is no such run or the merge
    // could change what the code does.
    public static ExpressionSyntax? GetMerged(BinaryExpressionSyntax top,
        SemanticModel model,
        SpeculativeBinding.Checks<BinaryExpressionSyntax> checks,
        CancellationToken cancellationToken)
    {
        // Literals merge into a literal, which converts as they did; an interpolated string can convert further, so
        // it is made once and checked with the other merges of its anchor.
        return HasInterpolatedPiece(top)
            ? checks.GetRewrite(top, model, cancellationToken)
            : Merge(top, model, cancellationToken);
    }

    // The one string this run becomes in a fix of its diagnostic by itself, without the other merges of its anchor, or
    // nothing when it is no such run or the merge alone could change what the code does.
    public static ExpressionSyntax? GetMergedAlone(BinaryExpressionSyntax top,
        SemanticModel model,
        SpeculativeBinding.Checks<BinaryExpressionSyntax> checks,
        CancellationToken cancellationToken)
    {
        return HasInterpolatedPiece(top)
            ? checks.GetRewriteAlone(top, model, cancellationToken)
            : Merge(top, model, cancellationToken);
    }

    // The one string a run already found to merge becomes from its pieces as they now stand. Fix All merges a run in a
    // hole of another first, so the run around it is merged with that string in its hole.
    public static ExpressionSyntax Remerge(BinaryExpressionSyntax run)
    {
        List<ExpressionSyntax>? pieces = GetPieces(run);

        if (pieces is null)
            return run;

        ExpressionSyntax? merged = pieces.Exists(static piece => piece is InterpolatedStringExpressionSyntax)
            ? MergeInterpolated(pieces)
            : MergeLiterals(pieces);

        return merged?.WithTriviaFrom(run) ?? run;
    }

    // A longer run continues through the addition this one is the left side of.
    private static bool ContinuesRun(BinaryExpressionSyntax top)
    {
        return top.Parent is BinaryExpressionSyntax parent
            && parent.IsKind(SyntaxKind.AddExpression)
            && parent.Left == top
            && IsPiece(parent.Right);
    }

    // The interpolated string a run merges into, whatever stands around it.
    private static InterpolatedStringExpressionSyntax? GetInterpolatedMerge(BinaryExpressionSyntax top, SemanticModel model, CancellationToken cancellationToken)
    {
        return Merge(top, model, cancellationToken) as InterpolatedStringExpressionSyntax;
    }

    // The pieces from left to right, when every operand of the run is one.
    private static List<ExpressionSyntax>? GetPieces(BinaryExpressionSyntax top)
    {
        List<ExpressionSyntax> pieces = [];
        ExpressionSyntax node = top;

        while (node is BinaryExpressionSyntax binary && binary.IsKind(SyntaxKind.AddExpression))
        {
            if (!IsPiece(binary.Right))
                return null;

            pieces.Add(binary.Right);

            node = binary.Left;
        }

        if (!IsPiece(node))
            return null;

        pieces.Add(node);
        pieces.Reverse();

        return pieces;
    }

    // The holes and texts a string is made of, with neighbouring texts joined, which a merge must reproduce exactly.
    private static List<string> GetShape(IEnumerable<ExpressionSyntax> pieces)
    {
        List<string> shape = [];
        string text = string.Empty;

        foreach (ExpressionSyntax piece in pieces)
        {
            if (piece is LiteralExpressionSyntax literal)
            {
                text += literal.Token.ValueText;

                continue;
            }

            foreach (InterpolatedStringContentSyntax content in ((InterpolatedStringExpressionSyntax)piece).Contents)
            {
                if (content is InterpolatedStringTextSyntax part)
                {
                    // The token's value keeps a brace escape doubled, though it stands for one brace.
                    text += part.TextToken
                        .ValueText
                        .Replace(oldValue: "{{", newValue: "{")
                        .Replace(oldValue: "}}", newValue: "}");

                    continue;
                }

                // An empty text between two holes still separates them, so it is recorded like any other text.
                shape.Add("T" + text);
                shape.Add("H" + content.ToString());

                text = string.Empty;
            }
        }

        shape.Add("T" + text);

        return shape;
    }

    // The text between a string's quotes, as written.
    private static string GetWrittenContents(ExpressionSyntax piece)
    {
        if (piece is LiteralExpressionSyntax literal)
            return literal.Token.Text.Substring(startIndex: 1, literal.Token.Text.Length - 2);

        // A plain interpolated string opens with $" and closes with ".
        string written = piece.ToString();

        return written.Substring(startIndex: 2, written.Length - 3);
    }

    // Whether this addition ends a run of pieces with an interpolated string among them, told from the syntax alone.
    private static bool HasInterpolatedPiece(BinaryExpressionSyntax top)
    {
        if (!top.IsKind(SyntaxKind.AddExpression) || ContinuesRun(top))
            return false;

        List<ExpressionSyntax>? pieces = GetPieces(top);

        return pieces is not null && pieces.Exists(static piece => piece is InterpolatedStringExpressionSyntax);
    }

    private static bool IsOnOneLine(BinaryExpressionSyntax top, SourceText text)
    {
        if (text.Lines.GetLineFromPosition(top.SpanStart).LineNumber != text.Lines.GetLineFromPosition(top.Span.End).LineNumber)
            return false;

        // A comment between the pieces is the author's, and a merge would have nowhere to put it.
        foreach (SyntaxTrivia trivia in top.DescendantTrivia())
        {
            if (top.Span.Contains(trivia.Span) && !trivia.IsKind(SyntaxKind.WhitespaceTrivia))
                return false;
        }

        return true;
    }

    // A plain string literal or a plain interpolated string; verbatim, raw, and UTF-8 strings escape differently.
    private static bool IsPiece(ExpressionSyntax expression)
    {
        return expression switch
        {
            LiteralExpressionSyntax literal => literal.IsKind(SyntaxKind.StringLiteralExpression)
                && literal.Token.IsKind(SyntaxKind.StringLiteralToken)
                && literal.Token.Text.StartsWith(value: "\"", StringComparison.Ordinal),
            InterpolatedStringExpressionSyntax interpolated => interpolated.StringStartToken
                .IsKind(SyntaxKind.InterpolatedStringStartToken),
            _ => false,
        };
    }

    // Whether the merge would hand a handler two texts in one call. An addition of interpolated strings converts to a
    // handler as one string, which takes each text and hole in turn, so two texts that meet where the pieces join would
    // reach it as one text, though every type stays the same.
    private static bool JoinsHandlerTexts(BinaryExpressionSyntax top, List<ExpressionSyntax> pieces, SemanticModel model, CancellationToken cancellationToken)
    {
        if (!ReachesHandler(top, model, cancellationToken))
            return false;

        bool text = false;

        foreach (InterpolatedStringExpressionSyntax piece in pieces.OfType<InterpolatedStringExpressionSyntax>())
        {
            foreach (InterpolatedStringContentSyntax content in piece.Contents)
            {
                if (text && content is InterpolatedStringTextSyntax)
                    return true;

                text = content is InterpolatedStringTextSyntax;
            }
        }

        return false;
    }

    // The one string a run merges into, an interpolated one only where a call it is passed to keeps its method; whether
    // every expression around it converts as before is checked with the other merges of its anchor.
    private static ExpressionSyntax? Merge(BinaryExpressionSyntax top, SemanticModel model, CancellationToken cancellationToken)
    {
        if (!top.IsKind(SyntaxKind.AddExpression) || ContinuesRun(top))
            return null;

        List<ExpressionSyntax>? pieces = GetPieces(top);

        if (pieces is null || !IsOnOneLine(top, top.SyntaxTree.GetText(cancellationToken)))
            return null;

        bool interpolated = pieces.Exists(static piece => piece is InterpolatedStringExpressionSyntax);
        ExpressionSyntax? merged = interpolated ? MergeInterpolated(pieces) : MergeLiterals(pieces);

        if (merged is null || (interpolated && JoinsHandlerTexts(top, pieces, model, cancellationToken)))
            return null;

        return interpolated && !SpeculativeBinding.KeepsBinding(top, merged, model, cancellationToken)
            ? null
            : merged.WithTriviaFrom(top);
    }

    private static ExpressionSyntax? MergeInterpolated(List<ExpressionSyntax> pieces)
    {
        // A literal moving into an interpolated string doubles its braces, which would otherwise open holes.
        IEnumerable<string> contents = pieces.Select(static piece => piece is LiteralExpressionSyntax ? GetWrittenContents(piece).Replace(oldValue: "{", newValue: "{{").Replace(oldValue: "}", newValue: "}}") : GetWrittenContents(piece));
        ExpressionSyntax merged = SyntaxFactory.ParseExpression("$\"" + string.Concat(contents) + "\"");

        return merged is not InterpolatedStringExpressionSyntax || merged.ContainsDiagnostics
            ? null
            : GetShape(pieces).SequenceEqual(GetShape(pieces: [merged]), StringComparer.Ordinal) ? merged : null;
    }

    private static ExpressionSyntax? MergeLiterals(List<ExpressionSyntax> pieces)
    {
        ExpressionSyntax merged = SyntaxFactory.ParseExpression("\"" + string.Concat(pieces.Select(GetWrittenContents)) + "\"");
        string value = string.Concat(pieces.Select(static piece => ((LiteralExpressionSyntax)piece).Token.ValueText));

        return merged is not LiteralExpressionSyntax literal || merged.ContainsDiagnostics
            ? null
            : string.Equals(literal.Token.ValueText, value, StringComparison.Ordinal) ? merged : null;
    }

    // Whether a handler takes the run, alone or as part of a longer addition of interpolated strings, whether the
    // addition is passed, assigned, or cast to the handler's type. The compiler builds the handler from the whole
    // addition, so the run's own operation leads to it only through additions of interpolated strings; a run that no
    // handler takes is a string concatenation and is told at once.
    private static bool ReachesHandler(ExpressionSyntax top, SemanticModel model, CancellationToken cancellationToken)
    {
        for (IOperation? operation = model.GetOperation(top, cancellationToken); operation is not null; operation = operation.Parent)
        {
            if (operation is IInterpolatedStringHandlerCreationOperation)
                return true;

            if (operation is not IInterpolatedStringAdditionOperation)
                return false;
        }

        return false;
    }
}
