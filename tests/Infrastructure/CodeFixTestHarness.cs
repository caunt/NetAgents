using System.Collections.Immutable;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

using NetAgents.Analyzers.CodeFixes.Documentation;
using NetAgents.Analyzers.CodeFixes.Formatting;
using NetAgents.Analyzers.CodeFixes.Ordering;
using NetAgents.Analyzers.CodeFixes.Readability;
using NetAgents.Analyzers.CodeFixes.StatementGroups;
using NetAgents.Analyzers.CodeFixes.TypeSafety;
using NetAgents.Analyzers.Documentation;
using NetAgents.Analyzers.Formatting;
using NetAgents.Analyzers.Formatting.Chains;
using NetAgents.Analyzers.Formatting.Clauses;
using NetAgents.Analyzers.Formatting.Members;
using NetAgents.Analyzers.Formatting.Operators;
using NetAgents.Analyzers.Formatting.Statements;
using NetAgents.Analyzers.Ordering;
using NetAgents.Analyzers.Readability;
using NetAgents.Analyzers.StatementGroups;
using NetAgents.Analyzers.TypeSafety;

namespace NetAgents.Analyzers.Tests.Infrastructure;

internal static class CodeFixTestHarness
{
    public static async Task AssertNoLiteralArgumentNameFix(string source)
    {
        using AdhocWorkspace workspace = new();

        Document document = CreateDocument(workspace, source);

        ImmutableArray<Diagnostic> diagnostics = await GetDiagnostics(document, new ExplicitLiteralArgumentNameAnalyzer())
            .ConfigureAwait(continueOnCapturedContext: false);

        Assert.False(diagnostics.IsEmpty);

        ExplicitLiteralArgumentNameCodeFixProvider provider = new();
        List<CodeAction> actions = [];

        foreach (Diagnostic diagnostic in diagnostics)
        {
            await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, associatedDiagnostics) => actions.Add(action), CancellationToken.None))
                .ConfigureAwait(continueOnCapturedContext: false);
        }

        Assert.Empty(actions);
    }

    public static async Task<int> CountFixes(string source, DiagnosticAnalyzer analyzer, CodeFixProvider provider)
    {
        using AdhocWorkspace workspace = new();

        Document document = CreateDocument(workspace, source);

        ImmutableArray<Diagnostic> diagnostics = await GetDiagnostics(document, analyzer).ConfigureAwait(continueOnCapturedContext: false);

        List<CodeAction> actions = [];

        Assert.False(diagnostics.IsEmpty);

        foreach (Diagnostic diagnostic in diagnostics)
        {
            await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostic, (action, associatedDiagnostics) => actions.Add(action), CancellationToken.None))
                .ConfigureAwait(continueOnCapturedContext: false);
        }

        return actions.Count;
    }

    public static async Task<string> FixArguments(string source, bool fixAll)
    {
        return await Fix(source, new ArgumentLayoutAnalyzer(), new ArgumentLayoutCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixBlockPadding(string source, bool fixAll)
    {
        return await Fix(source, new BlockPaddingAnalyzer(), new BlockPaddingCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixBraces(string source, bool fixAll)
    {
        return await Fix(source, new ControlFlowBracesAnalyzer(), new ControlFlowBracesCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixChains(string source, bool fixAll)
    {
        return await Fix(source, new ChainLayoutAnalyzer(), new ChainLayoutCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixDelegateCreations(string source, bool fixAll)
    {
        return await Fix(source, new DelegateCreationAnalyzer(), new DelegateCreationCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    // The text after the one fix offered for the diagnostic at this position among those reported, in the order
    // written, applied by itself.
    public static async Task<string> FixDiagnostic(string source, DiagnosticAnalyzer analyzer, CodeFixProvider provider, int position)
    {
        using AdhocWorkspace workspace = new();

        Document document = CreateDocument(workspace, source);
        Diagnostic[] diagnostics = [.. await GetDiagnostics(document, analyzer).ConfigureAwait(continueOnCapturedContext: false)];
        List<CodeAction> actions = [];

        Array.Sort(diagnostics, static (left, right) => left.Location.SourceSpan.Start - right.Location.SourceSpan.Start);

        await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostics[position], (action, associatedDiagnostics) => actions.Add(action), CancellationToken.None))
            .ConfigureAwait(continueOnCapturedContext: false);

        CodeAction fix = Assert.Single(actions);

        ImmutableArray<CodeActionOperation> operations = await fix.GetOperationsAsync(CancellationToken.None)
            .ConfigureAwait(continueOnCapturedContext: false);

        ApplyChangesOperation changes = Assert.Single(operations.OfType<ApplyChangesOperation>());
        Document? changedDocument = changes.ChangedSolution.GetDocument(document.Id);

        Assert.NotNull(changedDocument);

        return await DocumentText.Read(changedDocument).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixDocumentationProse(string source)
    {
        return await Fix(source, new DocumentationProseAnalyzer(), new DocumentationProseCodeFixProvider(), fixAll: false)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixDocumentationSentences(string source, bool fixAll)
    {
        return await Fix(source, new DocumentationSentenceAnalyzer(), new DocumentationSentenceCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixDocumentationTagFit(string source, bool fixAll)
    {
        return await Fix(source, new DocumentationTagFitAnalyzer(), new DocumentationTagFitCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixInvariantInterpolations(string source, bool fixAll)
    {
        return await Fix(source, new InvariantInterpolationAnalyzer(), new InvariantInterpolationCodeFixProvider(), fixAll)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLambdaBodies(string source, bool fixAll)
    {
        return await Fix(source, new LambdaBodyPlacementAnalyzer(), new LambdaBodyPlacementCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLambdaParameters(string source, bool fixAll)
    {
        return await Fix(source, new LambdaParameterLayoutAnalyzer(), new LambdaParameterLayoutCodeFixProvider(), fixAll)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLanguageKeywords(string source, bool fixAll)
    {
        return await Fix(source, new LanguageKeywordAnalyzer(), new LanguageKeywordCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLiteralArgumentNames(string source, bool fixAll)
    {
        return await Fix(source,
            new ExplicitLiteralArgumentNameAnalyzer(),
            new ExplicitLiteralArgumentNameCodeFixProvider(),
            fixAll)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLiteralComparisons(string source, bool fixAll)
    {
        return await Fix(source, new LiteralComparisonAnalyzer(), new LiteralComparisonCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixLiteralConcatenations(string source, bool fixAll)
    {
        return await Fix(source, new LiteralConcatenationAnalyzer(), new LiteralConcatenationCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixMemberOrdering(string source, bool fixAll)
    {
        return await Fix(source, new MemberOrderingAnalyzer(), new MemberOrderingCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixMethodSpacing(string source, bool fixAll)
    {
        return await Fix(source, new MethodSpacingAnalyzer(), new MethodSpacingCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixNestedTries(string source, bool fixAll)
    {
        return await Fix(source, new NestedTryAnalyzer(), new NestedTryCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixNumericConversions(string source, bool fixAll)
    {
        return await Fix(source, new NumericConversionAnalyzer(), new NumericConversionCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixOneLineStatements(string source, bool fixAll)
    {
        return await Fix(source, new OneLineStatementAnalyzer(), new OneLineStatementCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixOperators(string source, bool fixAll)
    {
        return await Fix(source, new OperatorLayoutAnalyzer(), new OperatorLayoutCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixQualifiedTypeImports(string source, bool fixAll)
    {
        return await Fix(source, new QualifiedTypeImportAnalyzer(), new QualifiedTypeImportCodeFixProvider(), fixAll)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixSpacing(string source, bool fixAll)
    {
        return await Fix(source, new StatementSpacingAnalyzer(), new StatementSpacingCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixStatementGroups(string source, bool fixAll)
    {
        return await Fix(source, new StatementGroupingAnalyzer(), new StatementGroupingCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixSummaryOpenings(string source, bool fixAll)
    {
        return await Fix(source, new SummaryOpeningAnalyzer(), new SummaryOpeningCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixValuePlacements(string source, bool fixAll)
    {
        return await Fix(source, new ValuePlacementAnalyzer(), new ValuePlacementCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixWhenClauses(string source, bool fixAll)
    {
        return await Fix(source, new WhenClausePlacementAnalyzer(), new WhenClausePlacementCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<string> FixWrappedMembers(string source, bool fixAll)
    {
        return await Fix(source, new WrappedMemberAnalyzer(), new WrappedMemberCodeFixProvider(), fixAll).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static async Task<ImmutableArray<Diagnostic>> GetDiagnostics(Document document, DiagnosticAnalyzer analyzer)
    {
        Compilation? compilation = await document.Project.GetCompilationAsync().ConfigureAwait(continueOnCapturedContext: false);

        Assert.NotNull(compilation);
        Assert.Empty(compilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));

        return await compilation.WithAnalyzers(analyzers: [analyzer])
            .GetAnalyzerDiagnosticsAsync()
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    private static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
        SyntaxNode sourceRoot = CSharpSyntaxTree.ParseText(source).GetRoot();

        OutputKind outputKind = sourceRoot.ChildNodes().OfType<GlobalStatementSyntax>().Any()
            ? OutputKind.ConsoleApplication
            : OutputKind.DynamicallyLinkedLibrary;

        Project project = workspace.AddProject(name: "CodeFixTests", LanguageNames.CSharp)
            .WithParseOptions(new CSharpParseOptions(LanguageVersion.CSharp14))
            .WithCompilationOptions(new CSharpCompilationOptions(outputKind, allowUnsafe: true))
            .AddMetadataReferences(AnalyzerTestHarness.References);

        Assert.True(workspace.TryApplyChanges(project.Solution));

        return workspace.AddDocument(project.Id, name: "ExampleType.cs", SourceText.From(source, Encoding.UTF8));
    }

    private static async Task<string> Fix(string source, DiagnosticAnalyzer analyzer, CodeFixProvider provider, bool fixAll)
    {
        using AdhocWorkspace workspace = new();

        Document document = CreateDocument(workspace, source);

        ImmutableArray<Diagnostic> diagnostics = await GetDiagnostics(document, analyzer).ConfigureAwait(continueOnCapturedContext: false);

        Assert.False(diagnostics.IsEmpty);

        List<CodeAction> actions = [];

        await provider.RegisterCodeFixesAsync(new CodeFixContext(document, diagnostics[index: 0], (action, associatedDiagnostics) => actions.Add(action), CancellationToken.None))
            .ConfigureAwait(continueOnCapturedContext: false);

        CodeAction action = Assert.Single(actions);

        if (fixAll)
        {
            FixAllContext context = new(document,
                provider,
                FixAllScope.Document,
                action.EquivalenceKey,
                diagnosticIds: [.. provider.FixableDiagnosticIds],
                new CodeFixDiagnosticProvider(analyzer),
                CancellationToken.None);

            FixAllProvider? fixAllProvider = provider.GetFixAllProvider();

            Assert.NotNull(fixAllProvider);

            CodeAction? fixAllAction = await fixAllProvider.GetFixAsync(context)
                .ConfigureAwait(continueOnCapturedContext: false);

            Assert.NotNull(fixAllAction);

            action = fixAllAction;
        }

        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None)
            .ConfigureAwait(continueOnCapturedContext: false);

        ApplyChangesOperation changes = Assert.Single(operations.OfType<ApplyChangesOperation>());
        Document? changedDocument = changes.ChangedSolution.GetDocument(document.Id);

        Assert.NotNull(changedDocument);

        // Only Fix all promises a clean document, so a single fix skips the extra analysis pass.
        if (fixAll)
        {
            ImmutableArray<Diagnostic> remaining = await GetDiagnostics(changedDocument, analyzer).ConfigureAwait(continueOnCapturedContext: false);

            Assert.True(remaining.IsEmpty);
        }

        return await DocumentText.Read(changedDocument).ConfigureAwait(continueOnCapturedContext: false);
    }
}
