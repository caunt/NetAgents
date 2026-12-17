using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NetAgents.Analyzers.Readability;
using NetAgents.Analyzers.Tests.Infrastructure;

namespace NetAgents.Analyzers.Tests.Readability;

/// <summary>
/// Covers interpolated strings passed through string.Create with the invariant culture, and the fix that writes alone
/// the ones no culture can change.
/// </summary>
public sealed class InvariantInterpolationTests
{
    private const string Method = "using System;\nusing System.Diagnostics;\nusing System.Globalization;\n\npublic static class ExampleType\n{\n"
        + "    public static string Run(string name, int count, DayOfWeek day, DayOfWeek? rest, bool ready, char letter, Guid identifier)\n    {\nBODY\n    }\n\n"
        + "    private static string Print(string value)\n    {\n        return value;\n    }\n\n"
        + "    private static string Pick(object value)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(IFormattable value)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Pick(Func<object> make)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(Func<IFormattable> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private sealed class Box\n    {\n        public Box(Func<object> make)\n        {\n        }\n\n"
        + "        public Box(Func<IFormattable> make)\n        {\n        }\n    }\n}\n";

    private const string Type = "using System;\nusing System.Globalization;\n\npublic static class ExampleType\n{\n"
        + "    private static readonly string Name = \"example\";\n\nMEMBER\n}\n";

    /// <summary>
    /// Verifies the call stays where a hole holds a number, a date, or a value of unknown type, where the provider is
    /// another culture, where a comment sits outside the string, and where the string alone would bind its call to an
    /// interpolated string handler.
    /// </summary>
    /// <param name="statements">A method body that must report nothing.</param>
    [Theory]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} has {count} items\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} at {DateTime.UtcNow}\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} costs {1.5}\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{(object)name} is ready\");")]
    [InlineData("return string.Create(CultureInfo.CurrentCulture, $\"{name} is ready\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, /* fixed */ $\"{name} is ready\");")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));\n\nreturn name;")]
    public async Task KeepsCallsThatCanChangeTheText(string statements)
    {
        Assert.Empty(await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), Wrap(statements)));
    }

    /// <summary>
    /// Verifies every call around a string.Create call binds to the same method after Fix All as before it: where the
    /// string would convert to an interpolated string handler with what stands beside it, as either operand of an
    /// addition of interpolated strings, with or without parentheses, passed to one method or another; where two calls
    /// are safe to unwrap one at a time but not together; in a branch of a conditional or switch expression; and where
    /// the string, as an argument or returned by a lambda passed to a method or a constructor, would convert to
    /// IFormattable.
    /// </summary>
    /// <param name="statements">A method body calling a method with an overload a string cannot bind to.</param>
    [Theory]
    [InlineData("Debug.Assert(ready, $\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name} is \") + $\"{day}\");\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, ($\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\")));\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name} is \") + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name}\"), string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("Debug.WriteLineIf(ready, $\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("return new System.Text.StringBuilder().Append($\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\")).ToString();")]
    [InlineData("Debug.Assert(ready, ready ? string.Create(CultureInfo.InvariantCulture, $\"{name}\") : $\"{day}\");\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, ready switch { true => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), false => $\"{day}\" });\n\nreturn name;")]
    [InlineData("return Pick(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));")]
    [InlineData("return Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));")]
    [InlineData("return Pick(() =>\n{\n    return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n});")]
    [InlineData("return Pick(() =>\n{\n    if (ready)\n        return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n    return name;\n});")]
    [InlineData("return Pick(() => Print(string.Create(CultureInfo.InvariantCulture, $\"{name}\")));")]
    [InlineData("return new Box(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\")).ToString();")]
    public async Task KeepsTheMethodsAroundItBound(string statements)
    {
        string written = Wrap(statements);

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), written);

        string rewritten = reported.Length == 0
            ? written
            : await CodeFixTestHarness.FixInvariantInterpolations(written, fixAll: true);

        Assert.Equal(GetCalledMethods(written), GetCalledMethods(rewritten));
    }

    /// <summary>
    /// Verifies a call and the call in one of its holes are both reported, since the hole takes a string from either
    /// and so neither changes what stands around the other.
    /// </summary>
    [Fact]
    public async Task ReportsACallInsideAnother()
    {
        string written = Wrap(statements: "return string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{name}\")} is ready\");");

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), written);

        Assert.Equal(expected: 2, reported.Length);
    }

    /// <summary>
    /// Verifies the string is written alone when its holes hold strings, enumerations, nullable ones included, a bool,
    /// a char, or a Guid, with format clauses kept, whether the call is a value, an argument, split over lines, or
    /// names its arguments; where it is joined to a literal, joined to an interpolated string that no handler overload
    /// can take, returned by a lambda or a local function, passed to a local function, or a branch of a conditional or
    /// switch expression, none of which changes what a call around it binds to; and that of two calls safe to unwrap
    /// only one at a time, the first is unwrapped.
    /// </summary>
    /// <param name="written">The statements as written.</param>
    /// <param name="expected">The statements after the fix.</param>
    [Theory]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");", "return $\"{name} is ready\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"ready\");", "return $\"ready\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{day} or {rest}\");", "return $\"{day} or {rest}\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{ready} {letter} {identifier:N}\");",
        "return $\"{ready} {letter} {identifier:N}\";")]
    [InlineData("return Print(string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));", "return Print($\"{name} is ready\");")]
    [InlineData("throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $\"{name} failed\"));",
        "throw new InvalidOperationException($\"{name} failed\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture,\n    $\"{name} is ready\");", "return $\"{name} is ready\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, handler: $\"{name} is ready\");", "return $\"{name} is ready\";")]
    [InlineData("return string.Create(provider: CultureInfo.InvariantCulture, handler: $\"{name} is ready\");", "return $\"{name} is ready\";")]
    [InlineData("return Print(\"state: \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));",
        "return Print(\"state: \" + $\"{day}\");")]
    [InlineData("return $\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\");", "return $\"{name} is \" + $\"{day}\";")]
    [InlineData("Func<string> make = () => string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");\n\nreturn make();",
        "Func<string> make = () => $\"{name} is ready\";\n\nreturn make();")]
    [InlineData("Debug.Assert(ready, \"state: \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;",
        "Debug.Assert(ready, \"state: \" + $\"{day}\");\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, ready ? string.Create(CultureInfo.InvariantCulture, $\"{name}\") : $\"{day}\");\n\nreturn name;",
        "Debug.Assert(ready, ready ? $\"{name}\" : $\"{day}\");\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, ready switch { true => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), false => $\"{day}\" });\n\nreturn name;",
        "Debug.Assert(ready, ready switch { true => $\"{name}\", false => $\"{day}\" });\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, Print($\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\")));\n\nreturn name;",
        "Debug.Assert(ready, Print($\"{name} is \" + $\"{day}\"));\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name} is \") + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;",
        "Debug.Assert(ready, $\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("Debug.Assert(ready, string.Create(CultureInfo.InvariantCulture, $\"{name}\"), string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;",
        "Debug.Assert(ready, $\"{name}\", string.Create(CultureInfo.InvariantCulture, $\"{day}\"));\n\nreturn name;")]
    [InlineData("return Pick(() => Print(string.Create(CultureInfo.InvariantCulture, $\"{name}\")));", "return Pick(() => Print($\"{name}\"));")]
    [InlineData("string Shout(string text) => text;\n\nreturn Shout($\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));",
        "string Shout(string text) => text;\n\nreturn Shout($\"{name} is \" + $\"{day}\");")]
    [InlineData("object Make() => string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");\n\nreturn (string)Make();",
        "object Make() => $\"{name} is ready\";\n\nreturn (string)Make();")]
    [InlineData("Func<string> make = () =>\n{\n    return string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");\n};\n\nreturn make();",
        "Func<string> make = () =>\n{\n    return $\"{name} is ready\";\n};\n\nreturn make();")]
    [InlineData("Func<string> make = () =>\n{\n    string Shout(string text) => text;\n\n    return Shout(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n};\n\nreturn make();",
        "Func<string> make = () =>\n{\n    string Shout(string text) => text;\n\n    return Shout($\"{name}\");\n};\n\nreturn make();")]
    public async Task WritesTheStringAlone(string written, string expected)
    {
        Assert.Equal(Wrap(expected), await CodeFixTestHarness.FixInvariantInterpolations(Wrap(written), fixAll: true));
    }

    /// <summary>
    /// Verifies the string is written alone where no statement stands around the call: in an expression-bodied
    /// property, method, or accessor, and in the initializer of a field or a property.
    /// </summary>
    /// <param name="written">The member as written.</param>
    /// <param name="expected">The member after the fix.</param>
    [Theory]
    [InlineData("    public static string Label => string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    public static string Label => $\"{Name} is ready\";")]
    [InlineData("    public static object GetLabel() => string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    public static object GetLabel() => $\"{Name} is ready\";")]
    [InlineData("    public static string Label { get => string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\"); }",
        "    public static string Label { get => $\"{Name} is ready\"; }")]
    [InlineData("    public static readonly object Label = string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    public static readonly object Label = $\"{Name} is ready\";")]
    [InlineData("    public static string Label { get; } = string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    public static string Label { get; } = $\"{Name} is ready\";")]
    [InlineData("    public static readonly Func<string> Make = () => string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    public static readonly Func<string> Make = () => $\"{Name} is ready\";")]
    public async Task WritesTheStringAloneInAMember(string written, string expected)
    {
        string source = Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal);

        string rewritten = await CodeFixTestHarness.FixInvariantInterpolations(source, fixAll: true);

        Assert.Equal(Type.Replace(oldValue: "MEMBER", expected, StringComparison.Ordinal), rewritten);
    }

    // The methods and constructors the source calls, in the order written, without the string.Create calls the fix removes.
    private static string GetCalledMethods(string source)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

        CSharpCompilation compilation = CSharpCompilation.Create(assemblyName: "BindingAssembly",
            syntaxTrees: [tree],
            AnalyzerTestHarness.References);

        SemanticModel model = compilation.GetSemanticModel(tree);

        IEnumerable<string> called = tree.GetRoot()
            .DescendantNodes()
            .Where(static node => node is InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax)
            .Select(node => model.GetSymbolInfo(node).Symbol?.ToDisplayString() ?? "unbound")
            .Where(static method => !method.StartsWith(value: "string.Create(", StringComparison.Ordinal));

        return string.Join(separator: "; ", called);
    }

    private static string Wrap(string statements)
    {
        return Method.Replace(oldValue: "BODY",
            Regex.Replace(statements, pattern: "^(?=.)", replacement: "        ", RegexOptions.Multiline),
            StringComparison.Ordinal);
    }
}
