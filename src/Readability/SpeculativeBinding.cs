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
/// Binds a rewritten node where the written one stands, to tell whether a fix keeps what the code around it means.
/// </summary>
/// <remarks>
/// The compiler binds only some nodes again on their own, the anchors: a statement, an expression body, a constructor
/// initializer, a primary constructor base, an initializer, a parameter's default value among them, and an attribute.
/// A rewrite is checked by binding its anchor rewritten.
/// </remarks>
internal static class SpeculativeBinding
{
    // The nearest node around this one that the compiler can bind again on its own.
    public static SyntaxNode? FindAnchor(SyntaxNode node)
    {
        SyntaxNode? initializer = null;

        foreach (SyntaxNode ancestor in node.Ancestors())
        {
            // A local declaration also offers its enclosing statement, which speculates more reliably.
            if (ancestor is EqualsValueClauseSyntax)
            {
                initializer ??= ancestor;

                continue;
            }

            if (ancestor is StatementSyntax or ArrowExpressionClauseSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax)
                return ancestor;
        }

        return initializer;
    }

    // An interpolated argument could bind to a method taking an interpolated string handler, so the call must still
    // bind to the same method once the expression is replaced. Only calls and constructions written out with their type
    // are checked; an argument anywhere else is left alone.
    public static bool KeepsBinding(ExpressionSyntax written, ExpressionSyntax replacement, SemanticModel model, CancellationToken cancellationToken)
    {
        SyntaxNode? parent = written.Parent;

        while (parent is ParenthesizedExpressionSyntax)
            parent = parent.Parent;

        if (parent is AttributeArgumentSyntax)
            return false;

        if (parent is not ArgumentSyntax argument)
            return true;

        // A target-typed new or an element access cannot be bound on its own, so only these two calls are checked.
        SyntaxNode? holder = argument.Parent?.Parent;

        if (holder is not ExpressionSyntax call || call is not (InvocationExpressionSyntax or ObjectCreationExpressionSyntax))
            return false;

        ISymbol? before = model.GetSymbolInfo(call, cancellationToken).Symbol;
        ExpressionSyntax rewritten = call.ReplaceNode(written, replacement);

        ISymbol? after = model.GetSpeculativeSymbolInfo(call.SpanStart, rewritten, SpeculativeBindingOption.BindAsExpression)
            .Symbol;

        return before is not null && SymbolEqualityComparer.Default.Equals(before, after);
    }

    // The semantic model of an anchor as rewritten, bound where the anchor stands, or nothing where the compiler
    // cannot bind such a node on its own.
    public static SemanticModel? Speculate(SemanticModel model, SyntaxNode anchor, SyntaxNode rewritten)
    {
        SemanticModel? speculative = null;
        int position = anchor.SpanStart;

        bool acquired = rewritten switch
        {
            StatementSyntax statement => model.TryGetSpeculativeSemanticModel(position, statement, out speculative),
            EqualsValueClauseSyntax clause => model.TryGetSpeculativeSemanticModel(position, clause, out speculative),
            ArrowExpressionClauseSyntax clause => model.TryGetSpeculativeSemanticModel(position, clause, out speculative),
            ConstructorInitializerSyntax initializer => model.TryGetSpeculativeSemanticModel(position,
                initializer,
                out speculative),
            PrimaryConstructorBaseTypeSyntax baseType => model.TryGetSpeculativeSemanticModel(position,
                baseType,
                out speculative),
            AttributeSyntax attribute => model.TryGetSpeculativeSemanticModel(position, attribute, out speculative),
            _ => false,
        };

        return acquired ? speculative : null;
    }

    // Whether the anchor binds as it did with these nodes rewritten together: each rewrite converts as the node it
    // replaces did, every expression around one of them converts as before, and every call around one of them that
    // bound to something still does. A call that binds to another method, constructor, indexer, or operator converts
    // the expression it is passed differently; one a rewrite makes ambiguous binds to nothing, though the compiler may
    // leave every type as it was.
    private static bool BindAlike(SyntaxNode anchor, Dictionary<SyntaxNode, ExpressionSyntax> rewrites, SemanticModel model, CancellationToken cancellationToken)
    {
        SyntaxNode[] written = [.. rewrites.Keys];
        IEnumerable<SyntaxNode> ancestors = written.SelectMany(node => node.Ancestors().TakeWhile(parent => parent != anchor));
        SyntaxNode[] around = [.. ancestors.Distinct()];

        // Tracking lets the expressions around the rewritten nodes be found again in the rewritten anchor.
        SyntaxNode tracked = anchor.TrackNodes(written.Concat(around));
        SyntaxNode[] current = [.. tracked.GetCurrentNodes(written)];

        // Each rewrite is marked as it takes its node's place, so it can be found again in the rewritten anchor. A
        // rewrite replaces its node whole, so none may hold another: the one inside would be lost with its marker.
        SyntaxAnnotation[] markers = [.. written.Select(static node => new SyntaxAnnotation())];
        Dictionary<SyntaxNode, ExpressionSyntax> marked = [];

        for (int index = 0; index < written.Length; index++)
            marked[current[index]] = rewrites[written[index]].WithAdditionalAnnotations(markers[index]);

        SyntaxNode rewritten = tracked.ReplaceNodes(current, (original, changed) => marked[original]);
        SemanticModel? speculative = Speculate(model, anchor, rewritten);

        if (speculative is null)
            return false;

        for (int index = 0; index < written.Length; index++)
        {
            SyntaxNode? rewrite = rewritten.GetAnnotatedNodes(markers[index]).FirstOrDefault();

            if (rewrite is null || !ConvertsAlike(written[index], rewrite, model, speculative, cancellationToken))
                return false;
        }

        foreach (SyntaxNode node in around)
        {
            SyntaxNode? now = rewritten.GetCurrentNode(node);

            if (now is not null && !ConvertsAlike(node, now, model, speculative, cancellationToken))
                return false;

            if (now is not null && !StaysBound(node, now, model, speculative, cancellationToken))
                return false;
        }

        // A constructor initializer, a primary constructor base, and an attribute call a constructor themselves.
        return StaysBound(anchor, rewritten, model, speculative, cancellationToken);
    }

    // Whether the compiler binds this node again on its own where it stands: a statement in a member body does, but a
    // statement in a lambda in a field or property initializer does not.
    private static bool BindsAlone(SyntaxNode anchor, SemanticModel model)
    {
        SyntaxNode copy = anchor.WithAdditionalAnnotations(new SyntaxAnnotation());

        return Speculate(model, anchor, copy) is not null;
    }

    // Whether a node bound again converts as it did: from the same type, to the same type, and through the same
    // user-defined conversion, if any. A handler type that also converts from a string takes a string through that
    // conversion, and an interpolated string through the handler's own, which builds the text with other code while
    // every type stays the same.
    private static bool ConvertsAlike(SyntaxNode written, SyntaxNode rewritten, SemanticModel model, SemanticModel speculative, CancellationToken cancellationToken)
    {
        if (written is not ExpressionSyntax || rewritten is not ExpressionSyntax)
            return true;

        TypeInfo before = model.GetTypeInfo(written, cancellationToken);
        TypeInfo after = speculative.GetTypeInfo(rewritten, cancellationToken);

        if (!IsSameType(before.Type, after.Type) || !IsSameType(before.ConvertedType, after.ConvertedType))
            return false;

        IMethodSymbol? was = model.GetConversion(written, cancellationToken).MethodSymbol;
        IMethodSymbol? now = speculative.GetConversion(rewritten, cancellationToken).MethodSymbol;

        if (was is null || now is null)
            return was is null && now is null;

        // A conversion of a type built with a local function's type parameter is declared anew with the type.
        return SymbolEqualityComparer.Default.Equals(was.OriginalDefinition, now.OriginalDefinition)
            && IsSameType(was.ContainingType, now.ContainingType);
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
        // An attribute of a type or a member stands in no statement or initializer, so it is bound on its own.
        SyntaxNode? anchor = FindAnchor(node) ?? node.Ancestors().OfType<AttributeSyntax>().FirstOrDefault();

        while (anchor is ReturnStatementSyntax)
        {
            SyntaxNode? function = FindFunction(anchor);

            if (function is LocalFunctionStatementSyntax)
                return function;

            if (function is not AnonymousFunctionExpressionSyntax)
                break;

            anchor = FindAnchor(function);
        }

        return anchor is ArrowExpressionClauseSyntax { Parent: LocalFunctionStatementSyntax local } ? local : anchor;
    }

    // Whether one node holds another within its text, in a hole or anywhere else.
    private static bool Holds(SyntaxNode outer, SyntaxNode inner)
    {
        return outer != inner && outer.Span.Contains(inner.Span);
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

    private static bool IsString(TypeInfo type)
    {
        return type.Type?.SpecialType == SpecialType.System_String
            && type.ConvertedType?.SpecialType == SpecialType.System_String;
    }

    // Whether the member or local function a return statement or an expression body belongs to is declared to return a
    // string, directly or as the result of its task. A lambda declares nothing: what it returns decides which delegate
    // it converts to.
    private static bool ReturnsString(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken)
    {
        SyntaxNode? function = FindFunction(node);

        if (function is null or AnonymousFunctionExpressionSyntax)
            return false;

        ITypeSymbol? returned = model.GetDeclaredSymbol(function, cancellationToken) switch
        {
            IMethodSymbol { IsAsync: true, ReturnType: INamedTypeSymbol { TypeArguments.Length: 1 } task } => task.TypeArguments[index: 0],
            IMethodSymbol method => method.ReturnType,
            IPropertySymbol property => property.Type,
            _ => null,
        };

        return returned?.SpecialType == SpecialType.System_String;
    }

    // Whether a rewrite of this node changes nothing around it, alone or with others: the node is a string that stands
    // where only a string can, the value of a variable, property, or parameter declared as one, or what a member or
    // local function declared to return one returns. Nothing there binds by what the string is written as.
    private static bool StandsAsString(SyntaxNode node, SemanticModel model, CancellationToken cancellationToken)
    {
        if (node is not ExpressionSyntax expression || !IsString(model.GetTypeInfo(expression, cancellationToken)))
            return false;

        SyntaxNode? parent = expression.Parent;

        while (parent is ParenthesizedExpressionSyntax)
            parent = parent.Parent;

        if (parent is EqualsValueClauseSyntax)
            return true;

        return parent is ReturnStatementSyntax or ArrowExpressionClauseSyntax && ReturnsString(parent, model, cancellationToken);
    }

    // Whether a node that bound to a symbol still binds to one; a call left with no overload that applies, or with
    // two that apply equally, binds to none.
    private static bool StaysBound(SyntaxNode written, SyntaxNode rewritten, SemanticModel model, SemanticModel speculative, CancellationToken cancellationToken)
    {
        // These bind as the expression in them, which may be a rewrite, a string that binds to nothing.
        if (written is ParenthesizedExpressionSyntax or CheckedExpressionSyntax)
            return true;

        if (written.IsKind(SyntaxKind.SuppressNullableWarningExpression))
            return true;

        return model.GetSymbolInfo(written, cancellationToken).Symbol is null
            || speculative.GetSymbolInfo(rewritten, cancellationToken).Symbol is not null;
    }

    // The rewrites a rule makes in each anchor it has checked, and whether the compiler binds a node again on its own,
    // so that the rewrites of one anchor are checked together and once, whichever of them is asked about first. The
    // rule's rewrite says what it would make of a node, whatever stands around it, or nothing where it makes nothing,
    // and must be the same string written another way: a string standing where only a string can is made unchecked.
    public sealed class Checks<TNode>(Func<TNode, SemanticModel, CancellationToken, InterpolatedStringExpressionSyntax?> rewrite)
        where TNode : SyntaxNode
    {
        // The longest run whose rewrites are made one at a time once it fails together: halving a run this short saves
        // bindings only where nearly all of it converts alike.
        private const int ShortRun = 16;

        // What the checks found: whether a rewrite converts alike alone, what each anchor makes, and whether the
        // compiler binds a node again on its own.
        private readonly ConcurrentDictionary<TNode, bool> _alone = new();
        private readonly ConcurrentDictionary<SyntaxNode, Dictionary<TNode, ExpressionSyntax>> _anchors = new();
        private readonly ConcurrentDictionary<SyntaxNode, bool> _bindable = new();

        // The rule's rewrite, and what it made of each node.
        private readonly Func<TNode, SemanticModel, CancellationToken, InterpolatedStringExpressionSyntax?> _rewrite = rewrite;
        private readonly ConcurrentDictionary<TNode, ExpressionSyntax> _rewrites = new();

        // What the rule makes of this node, or nothing when it makes nothing of it or the rewrite could convert
        // differently from the node together with the other rewrites made in its anchor. A rewrite standing where only
        // a string can changes nothing around it, so it is made without a check.
        public ExpressionSyntax? GetRewrite(TNode node, SemanticModel model, CancellationToken cancellationToken)
        {
            ExpressionSyntax? rewrite = Rewrite(node, model, cancellationToken);

            if (rewrite is null || StandsAsString(node, model, cancellationToken))
                return rewrite;

            SyntaxNode? anchor = FindCheckedAnchor(node, model);

            if (anchor is null)
                return null;

            Dictionary<TNode, ExpressionSyntax> kept = _anchors.GetOrAdd(anchor,
                checkedAnchor => Check(checkedAnchor, model, cancellationToken));

            return kept.TryGetValue(node, out ExpressionSyntax? made) ? made : null;
        }

        // What the rule makes of this node in a fix of this diagnostic by itself, without the other rewrites made in its
        // anchor: the rewrite made there, where it also converts alike alone. A string only adds conversions, so no
        // rewrite is known that keeps every binding together with others but not alone; checking it alone makes sure.
        public ExpressionSyntax? GetRewriteAlone(TNode node, SemanticModel model, CancellationToken cancellationToken)
        {
            ExpressionSyntax? rewrite = GetRewrite(node, model, cancellationToken);

            if (rewrite is null || StandsAsString(node, model, cancellationToken))
                return rewrite;

            SyntaxNode? anchor = FindCheckedAnchor(node, model);

            if (anchor is null)
                return null;

            Dictionary<SyntaxNode, ExpressionSyntax> alone = [];

            alone[node] = rewrite;

            return _alone.GetOrAdd(node, checkedNode => BindAlike(anchor, alone, model, cancellationToken)) ? rewrite : null;
        }

        // Keeps the rewrites of one level that convert alike apart from the rewrites that hold them, in the order written,
        // each only while the anchor converts alike with it, with those of the level kept before it, and with the
        // outermost made that hold none of the level, as MakeOutermost makes the outermost: two rewrites in the hole of
        // one left alone can change a call there only together.
        private static void KeepNested(SyntaxNode anchor,
            List<KeyValuePair<TNode, ExpressionSyntax>> level,
            Dictionary<SyntaxNode, ExpressionSyntax> made,
            Dictionary<TNode, ExpressionSyntax> kept,
            SemanticModel model,
            CancellationToken cancellationToken)
        {
            Dictionary<SyntaxNode, ExpressionSyntax> taken = [];

            foreach (KeyValuePair<SyntaxNode, ExpressionSyntax> outer in made)
            {
                if (!level.Exists(pair => Holds(outer.Key, pair.Key)))
                    taken[outer.Key] = outer.Value;
            }

            MakeRun(anchor, level, taken, model, cancellationToken);

            foreach (KeyValuePair<TNode, ExpressionSyntax> pair in level)
            {
                if (taken.ContainsKey(pair.Key))
                    kept[pair.Key] = pair.Value;
            }
        }

        // The outermost rewrites of an anchor that are made, in the order written, each only while the anchor converts
        // alike with it and with those made before it: two rewrites safe one at a time can still make an addition that
        // converts to a handler. They are made as MakeRun makes a run, so making all of them takes one binding, and one
        // more where two or more are made: the first made must convert alike alone too, since a fix of one diagnostic
        // starts there. Where it does not, which no input is known to cause, they are made one at a time instead.
        private static Dictionary<SyntaxNode, ExpressionSyntax> MakeOutermost(SyntaxNode anchor,
            List<KeyValuePair<TNode, ExpressionSyntax>> outermost,
            SemanticModel model,
            CancellationToken cancellationToken)
        {
            Dictionary<SyntaxNode, ExpressionSyntax> made = [];

            MakeRun(anchor, outermost, made, model, cancellationToken);

            if (made.Count < 2)
                return made;

            KeyValuePair<TNode, ExpressionSyntax> first = outermost.Find(pair => made.ContainsKey(pair.Key));
            Dictionary<SyntaxNode, ExpressionSyntax> alone = [];

            alone[first.Key] = first.Value;

            if (BindAlike(anchor, alone, model, cancellationToken))
                return made;

            made.Clear();

            foreach (KeyValuePair<TNode, ExpressionSyntax> pair in outermost)
            {
                Dictionary<SyntaxNode, ExpressionSyntax> trial = new(made)
                {
                    [pair.Key] = pair.Value
                };

                if (BindAlike(anchor, trial, model, cancellationToken))
                    made[pair.Key] = pair.Value;
            }

            return made;
        }

        // Makes the rewrites of this run that convert alike with those made before them: all at once where they do
        // together, otherwise each half in turn, and those of a short run each in turn, since halving a run takes fewer
        // bindings only where most of it converts alike.
        private static void MakeRun(SyntaxNode anchor,
            List<KeyValuePair<TNode, ExpressionSyntax>> run,
            Dictionary<SyntaxNode, ExpressionSyntax> made,
            SemanticModel model,
            CancellationToken cancellationToken)
        {
            if (run.Count == 0)
                return;

            Dictionary<SyntaxNode, ExpressionSyntax> trial = new(made);

            foreach (KeyValuePair<TNode, ExpressionSyntax> pair in run)
                trial[pair.Key] = pair.Value;

            if (BindAlike(anchor, trial, model, cancellationToken))
            {
                foreach (KeyValuePair<TNode, ExpressionSyntax> pair in run)
                    made[pair.Key] = pair.Value;

                return;
            }

            if (run.Count == 1)
                return;

            if (run.Count <= ShortRun)
            {
                foreach (KeyValuePair<TNode, ExpressionSyntax> pair in run)
                    MakeRun(anchor, run: [pair], made, model, cancellationToken);

                return;
            }

            int half = run.Count / 2;

            MakeRun(anchor, run.GetRange(index: 0, half), made, model, cancellationToken);
            MakeRun(anchor, run.GetRange(half, run.Count - half), made, model, cancellationToken);
        }

        // The rewrites checked in this anchor that the rule makes: the outermost as MakeOutermost makes them, and each
        // rewrite in a hole of another checked apart from it, together with the outermost made elsewhere, because the
        // hole takes a string from either, so neither changes what stands around the other. Rewrites held by as many
        // others form a level, none of which holds another, so a level is checked as KeepNested keeps it.
        private Dictionary<TNode, ExpressionSyntax> Check(SyntaxNode anchor, SemanticModel model, CancellationToken cancellationToken)
        {
            List<KeyValuePair<TNode, ExpressionSyntax>> found = FindCandidates(anchor, model, cancellationToken);
            List<KeyValuePair<TNode, ExpressionSyntax>> outermost = found.FindAll(pair => !found.Exists(other => Holds(other.Key, pair.Key)));
            Dictionary<SyntaxNode, ExpressionSyntax> made = MakeOutermost(anchor, outermost, model, cancellationToken);
            Dictionary<TNode, ExpressionSyntax> kept = [];

            foreach (KeyValuePair<TNode, ExpressionSyntax> pair in outermost)
            {
                if (made.ContainsKey(pair.Key))
                    kept[pair.Key] = pair.Value;
            }

            IEnumerable<IGrouping<int, KeyValuePair<TNode, ExpressionSyntax>>> levels = found.Where(pair => found.Exists(other => Holds(other.Key, pair.Key)))
                .GroupBy(pair => found.Count(other => Holds(other.Key, pair.Key)));

            foreach (IGrouping<int, KeyValuePair<TNode, ExpressionSyntax>> level in levels)
                KeepNested(anchor, level: [.. level], made, kept, model, cancellationToken);

            return kept;
        }

        // The rewrites of this anchor's nodes that are checked here, in the order written. One standing where only a
        // string can is made without a check, and one whose own anchor is a node around this one is checked there.
        private List<KeyValuePair<TNode, ExpressionSyntax>> FindCandidates(SyntaxNode anchor, SemanticModel model, CancellationToken cancellationToken)
        {
            List<KeyValuePair<TNode, ExpressionSyntax>> found = [];

            foreach (TNode node in anchor.DescendantNodes().OfType<TNode>())
            {
                cancellationToken.ThrowIfCancellationRequested();

                ExpressionSyntax? rewrite = Rewrite(node, model, cancellationToken);

                if (rewrite is null || StandsAsString(node, model, cancellationToken))
                    continue;

                if (FindCheckedAnchor(node, model) == anchor)
                    found.Add(new(node, rewrite));
            }

            return found;
        }

        // The node a rewrite is checked in: the nearest one around it that the compiler binds again on its own where
        // it stands, moving out from one it cannot.
        private SyntaxNode? FindCheckedAnchor(SyntaxNode node, SemanticModel model)
        {
            SyntaxNode? anchor = FindNearestAnchor(node);

            while (anchor is not null && !_bindable.GetOrAdd(anchor, candidate => BindsAlone(candidate, model)))
                anchor = FindNearestAnchor(anchor);

            return anchor;
        }

        // What the rule makes of a node, whatever stands around it. A node is asked about when the rule asks for its
        // rewrite and again by its anchor's check, so what is made of it is kept; that nothing is made of one is not.
        private ExpressionSyntax? Rewrite(TNode node, SemanticModel model, CancellationToken cancellationToken)
        {
            if (_rewrites.TryGetValue(node, out ExpressionSyntax? kept))
                return kept;

            ExpressionSyntax? made = _rewrite(node, model, cancellationToken);

            if (made is not null)
                _rewrites[node] = made;

            return made;
        }
    }
}
