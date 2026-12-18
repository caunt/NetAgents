using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace NetAgents.Analyzers.Readability;

/// <summary>
/// Finds an interpolated string passed through <c>string.Create(CultureInfo.InvariantCulture, …)</c> whose holes print
/// the same under every culture, which the string alone writes.
/// </summary>
/// <remarks>
/// <para>
/// <c>string.Create(CultureInfo.InvariantCulture, $"{name} is ready")</c> becomes <c>$"{name} is ready"</c>. The
/// culture only reaches a value that formats itself through it, so a call is found when every hole holds a string, a
/// <c>bool</c>, a <c>char</c>, an enumeration, or a <c>Guid</c>, nullable or not. A number, a date, or any other type
/// keeps the call, because it can print differently from one culture to the next.
/// </para>
/// <para>
/// An interpolated string converts where a string does not: to an interpolated string handler, alone or as an
/// addition of nothing but interpolated strings, and to <c>IFormattable</c>. A method, a constructor, an indexer, or an
/// operator it is passed to, directly or as what a lambda returns, may then be another one. So the string must leave
/// every expression around it converting to the same type as before, together with the strings unwrapped before it in
/// the same anchor: the node the compiler binds again on its own around the call. A call holding a comment outside the
/// string is left alone, because the comment would be lost.
/// </para>
/// </remarks>
internal static class InvariantInterpolation
{
    public const string RuleIdentifier = "NETAGENTS0056";

    // Whether the anchor converts as it did with these calls unwrapped together: each string as its call did, and
    // every expression around one of them. A call around one of them that binds to another method, constructor,
    // indexer, or operator converts the expression it is passed differently, so this covers them too.
    private static bool BindAlike(SyntaxNode anchor, List<InvocationExpressionSyntax> unwrapped, SemanticModel model, CancellationToken cancellationToken)
    {
        IEnumerable<SyntaxNode> ancestors = unwrapped.SelectMany(call => call.Ancestors().TakeWhile(node => node != anchor));
        SyntaxNode[] around = [.. ancestors.Distinct()];
        SyntaxNode tracked = anchor.TrackNodes(unwrapped.Concat(around));
        InvocationExpressionSyntax[] current = [.. tracked.GetCurrentNodes(unwrapped)];

        // Each string is marked as it takes its call's place, so it can be found again in the rewritten anchor.
        SyntaxAnnotation[] markers = [.. current.Select(static call => new SyntaxAnnotation())];

        SyntaxNode rewritten = tracked.ReplaceNodes(current,
            (original, changed) => Mark(changed, markers[Array.IndexOf(current, original)]));

        SemanticModel? speculative = ExplicitLiteralArgumentName.Speculate(model, anchor, rewritten);

        if (speculative is null)
            return false;

        for (int index = 0; index < unwrapped.Count; index++)
        {
            SyntaxNode? text = rewritten.GetAnnotatedNodes(markers[index]).FirstOrDefault();

            if (text is null || !ConvertsAlike(unwrapped[index], text, model, speculative, cancellationToken))
                return false;
        }

        foreach (SyntaxNode node in around)
        {
            SyntaxNode? now = rewritten.GetCurrentNode(node);

            if (now is not null && !ConvertsAlike(node, now, model, speculative, cancellationToken))
                return false;
        }

        return true;
    }

    // Whether the compiler binds this node again on its own where it stands: a statement in a member body does, but a
    // statement in a lambda in a field or property initializer does not.
    private static bool BindsAlone(SyntaxNode anchor, SemanticModel model)
    {
        SyntaxNode copy = anchor.WithAdditionalAnnotations(new SyntaxAnnotation());

        return ExplicitLiteralArgumentName.Speculate(model, anchor, copy) is not null;
    }

    private static bool ConvertsAlike(SyntaxNode written, SyntaxNode rewritten, SemanticModel model, SemanticModel speculative, CancellationToken cancellationToken)
    {
        if (written is not ExpressionSyntax || rewritten is not ExpressionSyntax)
            return true;

        TypeInfo before = model.GetTypeInfo(written, cancellationToken);
        TypeInfo after = speculative.GetTypeInfo(rewritten, cancellationToken);

        return IsSameType(before.Type, after.Type) && IsSameType(before.ConvertedType, after.ConvertedType);
    }

    // The lambda, local function, accessor, or member a statement belongs to.
    private static SyntaxNode? FindFunction(SyntaxNode statement)
    {
        foreach (SyntaxNode ancestor in statement.Ancestors())
        {
            bool declared = ancestor is LocalFunctionStatementSyntax or AccessorDeclarationSyntax or MemberDeclarationSyntax;

            if (declared || ancestor is AnonymousFunctionExpressionSyntax)
                return ancestor;
        }

        return null;
    }

    // The nearest node around this one that can be bound again with the meaning it has here. A return statement bound
    // alone takes the return type of the member around it, so from one in a lambda the anchor is the one around the
    // lambda, since what a lambda returns decides which delegate it converts to, and one in a local function, like the
    // expression body of a local function, is bound with the whole local function.
    private static SyntaxNode? FindNearestAnchor(SyntaxNode node)
    {
        SyntaxNode? anchor = ExplicitLiteralArgumentName.FindAnchor(node);

        while (anchor is ReturnStatementSyntax)
        {
            SyntaxNode? function = FindFunction(anchor);

            if (function is LocalFunctionStatementSyntax)
                return function;

            if (function is not AnonymousFunctionExpressionSyntax)
                break;

            anchor = ExplicitLiteralArgumentName.FindAnchor(function);
        }

        return anchor is ArrowExpressionClauseSyntax { Parent: LocalFunctionStatementSyntax local } ? local : anchor;
    }

    private static ArgumentSyntax? GetArgument(InvocationExpressionSyntax call, IParameterSymbol parameter)
    {
        SeparatedSyntaxList<ArgumentSyntax> arguments = call.ArgumentList.Arguments;

        foreach (ArgumentSyntax argument in arguments)
        {
            if (argument.NameColon?.Name.Identifier.ValueText == parameter.Name)
                return argument;
        }

        ArgumentSyntax positional = arguments[parameter.Ordinal];

        return positional.NameColon is null ? positional : null;
    }

    // The string of a call that prints the same without it and that the rule reported before it checked every
    // expression around it, so the check only ever narrows what the rule reports.
    private static InterpolatedStringExpressionSyntax? GetText(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken)
    {
        if (call.ArgumentList.Arguments.Count != 2 || call.ContainsDirectives || !IsNamedCreate(call.Expression))
            return null;

        if (model.GetSymbolInfo(call, cancellationToken).Symbol is not IMethodSymbol method || !IsFormattingCreate(method))
            return null;

        ArgumentSyntax? provider = GetArgument(call, method.Parameters[index: 0]);
        ArgumentSyntax? handler = GetArgument(call, method.Parameters[index: 1]);

        return provider is null || handler?.Expression is not InterpolatedStringExpressionSyntax text
            ? null
            : !IsInvariantCulture(provider.Expression, model, cancellationToken) || HasCommentOutside(call, text)
                ? null
                : IgnoresCulture(text, model, cancellationToken) && LiteralConcatenation.KeepsBinding(call, text, model, cancellationToken)
                    ? text
                    : null;
    }

    // The call's own leading and trailing trivia move onto the string, so only a comment between them is lost.
    private static bool HasCommentOutside(InvocationExpressionSyntax call, InterpolatedStringExpressionSyntax text)
    {
        return call.DescendantTrivia()
            .Any(trivia => call.Span.Contains(trivia.SpanStart) && !text.Span.Contains(trivia.SpanStart) && trivia.Kind() is SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia);
    }

    private static bool IgnoresCulture(InterpolatedStringExpressionSyntax text, SemanticModel model, CancellationToken cancellationToken)
    {
        foreach (InterpolatedStringContentSyntax content in text.Contents)
        {
            if (content is InterpolationSyntax hole && !IgnoresCulture(hole, model, cancellationToken))
                return false;
        }

        return true;
    }

    // The culture reaches a value only when the value formats itself through it, and these types never do: a string
    // and a bool are not formattable, an enumeration is written by name, and a char and a Guid ignore the culture.
    private static bool IgnoresCulture(InterpolationSyntax hole, SemanticModel model, CancellationToken cancellationToken)
    {
        ITypeSymbol? type = model.GetTypeInfo(hole.Expression, cancellationToken).Type;

        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            type = nullable.TypeArguments[index: 0];

        return type is not null
            && (type.SpecialType is SpecialType.System_String or SpecialType.System_Boolean or SpecialType.System_Char
                || type.TypeKind is TypeKind.Enum
                || type.ToDisplayString() is "System.Guid");
    }

    // The overload that formats an interpolated string with a provider and nothing else.
    private static bool IsFormattingCreate(IMethodSymbol method)
    {
        return method is { Name: "Create", ContainingType.SpecialType: SpecialType.System_String, Parameters.Length: 2 }
            && method.Parameters[index: 0].Type.Name is "IFormatProvider"
            && method.Parameters[index: 1].Type.Name is "DefaultInterpolatedStringHandler";
    }

    private static bool IsInvariantCulture(ExpressionSyntax expression, SemanticModel model, CancellationToken cancellationToken)
    {
        return model.GetSymbolInfo(expression, cancellationToken).Symbol is IPropertySymbol { Name: "InvariantCulture" } property
            && property.ContainingType.ToDisplayString() is "System.Globalization.CultureInfo";
    }

    private static bool IsNamedCreate(ExpressionSyntax expression)
    {
        return expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Create" };
    }

    // A constructed type is the same when it is built from the same definition with the same type arguments, its own and
    // those of the types it is nested in.
    private static bool IsSameConstruction(INamedTypeSymbol written, INamedTypeSymbol rebound)
    {
        if (!SymbolEqualityComparer.Default.Equals(written.OriginalDefinition, rebound.OriginalDefinition))
            return false;

        for (int index = 0; index < written.TypeArguments.Length; index++)
        {
            if (!IsSameType(written.TypeArguments[index], rebound.TypeArguments[index]))
                return false;
        }

        return IsSameType(written.ContainingType, rebound.ContainingType);
    }

    // Whether a type bound again is the type it was. Binding a local function again declares it anew, with type
    // parameters of its own, so a type parameter of a local function stands for the one of the same name and position
    // in the local function of the same name, wherever it appears in a type.
    private static bool IsSameType(ITypeSymbol? written, ITypeSymbol? rebound)
    {
        if (SymbolEqualityComparer.Default.Equals(written, rebound))
            return true;

        if (written is ITypeParameterSymbol { DeclaringMethod: { MethodKind: MethodKind.LocalFunction } function } parameter)
        {
            return rebound is ITypeParameterSymbol { DeclaringMethod: { MethodKind: MethodKind.LocalFunction } redeclared } other
                && parameter.Ordinal == other.Ordinal
                && string.Equals(parameter.Name, other.Name, StringComparison.Ordinal)
                && string.Equals(function.Name, redeclared.Name, StringComparison.Ordinal);
        }

        if (written is IArrayTypeSymbol array)
        {
            return rebound is IArrayTypeSymbol other
                && array.Rank == other.Rank
                && IsSameType(array.ElementType, other.ElementType);
        }

        return written is INamedTypeSymbol { IsGenericType: true } named
            && rebound is INamedTypeSymbol { IsGenericType: true } constructed
            && IsSameConstruction(named, constructed);
    }

    // The interpolated string among the call's two arguments, in the call's place and carrying the marker.
    private static ExpressionSyntax Mark(InvocationExpressionSyntax call, SyntaxAnnotation marker)
    {
        foreach (ArgumentSyntax argument in call.ArgumentList.Arguments)
        {
            if (argument.Expression is InterpolatedStringExpressionSyntax text)
                return text.WithTriviaFrom(call).WithAdditionalAnnotations(marker);
        }

        return call;
    }

    // The anchors the rule has checked, each with the calls in it that it reports, and whether the compiler binds a node
    // again on its own, so that the calls of one anchor are checked together and once, whichever of them is asked about
    // first.
    public sealed class Checks
    {
        private readonly ConcurrentDictionary<SyntaxNode, Dictionary<InvocationExpressionSyntax, InterpolatedStringExpressionSyntax>> _anchors = new();
        private readonly ConcurrentDictionary<SyntaxNode, bool> _bindable = new();

        // The interpolated string the call becomes, or nothing when it is no such call or the string alone could print
        // or convert differently.
        public InterpolatedStringExpressionSyntax? GetUnwrapped(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken)
        {
            if (GetText(call, model, cancellationToken) is null)
                return null;

            SyntaxNode? anchor = FindAnchor(call, model);

            if (anchor is null)
                return null;

            Dictionary<InvocationExpressionSyntax, InterpolatedStringExpressionSyntax> reported = _anchors.GetOrAdd(anchor,
                checkedAnchor => Check(checkedAnchor, model, cancellationToken));

            return reported.TryGetValue(call, out InterpolatedStringExpressionSyntax? text) ? text : null;
        }

        // The calls checked in this anchor that the rule reports, each with the string it becomes. They are unwrapped
        // in the order written, each only while the anchor converts alike with it and with those before it, which is the
        // state Fix All leaves: two strings safe one at a time can still make an addition that converts to a handler.
        private Dictionary<InvocationExpressionSyntax, InterpolatedStringExpressionSyntax> Check(SyntaxNode anchor, SemanticModel model, CancellationToken cancellationToken)
        {
            Dictionary<InvocationExpressionSyntax, InterpolatedStringExpressionSyntax> reported = [];
            List<InvocationExpressionSyntax> unwrapped = [];

            foreach (InvocationExpressionSyntax call in anchor.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                cancellationToken.ThrowIfCancellationRequested();

                InterpolatedStringExpressionSyntax? text = GetText(call, model, cancellationToken);

                if (text is null || FindAnchor(call, model) != anchor)
                    continue;

                // A call in a hole of an unwrapped call is checked apart from it, because the hole takes a string from
                // either, so neither changes what stands around the other.
                bool apart = unwrapped.Exists(outer => outer.Span.Contains(call.Span));
                List<InvocationExpressionSyntax> together = [.. unwrapped.Where(outer => !outer.Span.Contains(call.Span)), call];

                if (!BindAlike(anchor, together, model, cancellationToken))
                    continue;

                reported[call] = text.WithTriviaFrom(call);

                if (!apart)
                    unwrapped.Add(call);
            }

            return reported;
        }

        // The node a call is checked in: the nearest one around it that the compiler binds again on its own where it
        // stands, moving out from one it cannot.
        private SyntaxNode? FindAnchor(InvocationExpressionSyntax call, SemanticModel model)
        {
            SyntaxNode? anchor = FindNearestAnchor(call);

            while (anchor is not null && !_bindable.GetOrAdd(anchor, node => BindsAlone(node, model)))
                anchor = FindNearestAnchor(anchor);

            return anchor;
        }
    }
}
