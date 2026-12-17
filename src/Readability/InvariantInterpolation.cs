using System;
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
/// addition of nothing but interpolated strings, and to <c>IFormattable</c>. A call it is passed to, or the call a
/// lambda returning it is passed to, may then bind to another method. So the string must leave every expression around
/// it converting as before and every call around it bound to the same method, together with the strings of the same
/// statement unwrapped before it. A call holding a comment outside the string is left alone, because the comment would
/// be lost.
/// </para>
/// </remarks>
internal static class InvariantInterpolation
{
    public const string RuleIdentifier = "NETAGENTS0056";

    // The interpolated string the call becomes, or nothing when it is no such call or the string alone could print or
    // bind differently.
    public static InterpolatedStringExpressionSyntax? GetUnwrapped(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken)
    {
        InterpolatedStringExpressionSyntax? text = GetText(call, model, cancellationToken);

        return text is not null && KeepsBindings(call, model, cancellationToken) ? text.WithTriviaFrom(call) : null;
    }

    // Whether the statement means the same with these calls unwrapped together: every expression around one of them
    // keeps its type and the type it converts to, and every call around one of them binds to the same method.
    private static bool BindAlike(SyntaxNode anchor, List<InvocationExpressionSyntax> unwrapped, SemanticModel model, CancellationToken cancellationToken)
    {
        IEnumerable<SyntaxNode> ancestors = unwrapped.SelectMany(call => call.Ancestors().TakeWhile(node => node != anchor));
        SyntaxNode[] around = [.. ancestors.Distinct()];
        SyntaxNode tracked = anchor.TrackNodes(unwrapped.Concat(around));
        InvocationExpressionSyntax[] current = [.. tracked.GetCurrentNodes(unwrapped)];

        // Each string is marked as it takes its call's place, so it can be found again in the rewritten statement.
        SyntaxAnnotation[] markers = [.. current.Select(static call => new SyntaxAnnotation())];

        SyntaxNode rewritten = tracked.ReplaceNodes(current,
            (original, changed) => Mark(changed, markers[Array.IndexOf(current, original)]));

        SemanticModel? speculative = ExplicitLiteralArgumentName.Speculate(model, anchor, rewritten);

        if (speculative is null || !StandsAlike(anchor, rewritten, model, speculative, cancellationToken))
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

            if (now is not null && !StandsAlike(node, now, model, speculative, cancellationToken))
                return false;
        }

        return true;
    }

    private static bool ConvertsAlike(SyntaxNode written, SyntaxNode rewritten, SemanticModel model, SemanticModel speculative, CancellationToken cancellationToken)
    {
        if (written is not ExpressionSyntax || rewritten is not ExpressionSyntax)
            return true;

        TypeInfo before = model.GetTypeInfo(written, cancellationToken);
        TypeInfo after = speculative.GetTypeInfo(rewritten, cancellationToken);
        bool typed = SymbolEqualityComparer.Default.Equals(before.Type, after.Type);

        return typed && SymbolEqualityComparer.Default.Equals(before.ConvertedType, after.ConvertedType);
    }

    // The node bound again to check a call: the nearest one the compiler can bind on its own, or, from a return
    // statement of a lambda, the one around the lambda, since what a lambda returns decides which delegate it converts
    // to, and with it which method the call it is passed to binds to. A local function is bound whole, because its
    // expression body alone would be bound as the body of the method around it, with that method's return type.
    private static SyntaxNode? FindAnchor(SyntaxNode node)
    {
        SyntaxNode? anchor = ExplicitLiteralArgumentName.FindAnchor(node);

        while (anchor is ReturnStatementSyntax && FindFunction(anchor) is AnonymousFunctionExpressionSyntax lambda)
            anchor = ExplicitLiteralArgumentName.FindAnchor(lambda);

        return anchor is ArrowExpressionClauseSyntax { Parent: LocalFunctionStatementSyntax function } ? function : anchor;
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

    // The string of a call that prints the same without it and that the rule reported before it checked every call
    // around it, so the check only ever narrows what the rule reports.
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

    private static bool IsLocalFunction(ISymbol? symbol)
    {
        return symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction };
    }

    private static bool IsNamedCreate(ExpressionSyntax expression)
    {
        return expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Create" };
    }

    // An interpolated string, or an addition of nothing but interpolated strings, converts to an interpolated string
    // handler or to IFormattable where a string does not, so every call around this one must still bind to the same
    // method. The calls of one statement are unwrapped in the order written, each only while that holds for it and for
    // those before it, which is the state Fix All leaves: two strings safe one at a time can still make such an
    // addition between them. A call in a hole of another is checked apart from it, because the hole takes a string
    // from either, so neither changes what stands around the other.
    private static bool KeepsBindings(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken)
    {
        SyntaxNode? anchor = FindAnchor(call);

        if (anchor is null)
            return false;

        List<InvocationExpressionSyntax> unwrapped = [];

        foreach (InvocationExpressionSyntax found in anchor.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (found.SpanStart > call.SpanStart)
                break;

            bool nested = found.Span.Contains(call.Span) || unwrapped.Exists(outer => outer.Span.Contains(found.Span));

            if (found != call && (nested || GetText(found, model, cancellationToken) is null))
                continue;

            unwrapped.Add(found);

            if (!BindAlike(anchor, unwrapped, model, cancellationToken))
                unwrapped.RemoveAt(unwrapped.Count - 1);
        }

        return unwrapped.Contains(call);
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

    // The node converts as it did, and where it calls something, a method, a constructor, or an indexer, it is the
    // same one.
    private static bool StandsAlike(SyntaxNode written, SyntaxNode rewritten, SemanticModel model, SemanticModel speculative, CancellationToken cancellationToken)
    {
        if (!ConvertsAlike(written, rewritten, model, speculative, cancellationToken))
            return false;

        bool calls = written is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax or ElementAccessExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax;

        if (!calls)
            return true;

        ISymbol? before = model.GetSymbolInfo(written, cancellationToken).Symbol;
        ISymbol? after = speculative.GetSymbolInfo(rewritten, cancellationToken).Symbol;

        // A local function declared inside what was bound again is another symbol there, and a call binds to a local
        // function by its name alone.
        return IsLocalFunction(before) && IsLocalFunction(after)
            ? before?.Name == after?.Name
            : SymbolEqualityComparer.Default.Equals(before, after);
    }
}
