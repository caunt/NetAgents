using System.Globalization;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Text;

using NetAgents.Analyzers.CodeFixes.Readability;
using NetAgents.Analyzers.Readability;
using NetAgents.Analyzers.Tests.Infrastructure;

namespace NetAgents.Analyzers.Tests.Readability;

/// <summary>
/// Covers string literals and interpolated strings joined with + on one line, and the fix that writes them as one.
/// </summary>
public sealed class LiteralConcatenationTests
{
    private const string Method = "public static class ExampleType\n{\n    public static string Run(string name, int count)\n    {\nBODY\n    }\n\n"
        + "    private static string Print(string value)\n    {\n        return value;\n    }\n}\n";

    private const string Type = "using System;\nusing System.Diagnostics;\nusing System.Threading.Tasks;\n\n"
        + "public static class ExampleType\n{\n    private static readonly string Name = \"example\";\n\nMEMBER\n\n"
        + "    private static string Print(string value)\n    {\n        return value;\n    }\n\n"
        + "    private static string Pick(object value)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(IFormattable value)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Pick(Func<object> make)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(Func<IFormattable> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Pick(Func<object> make, int count)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(Func<IFormattable> make, long count)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Pick(Func<Task<object>> make)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(Func<Task<IFormattable>> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Choose(Func<IComparable> make)\n    {\n        return \"comparable\";\n    }\n\n"
        + "    private static string Choose(Func<IFormattable> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Choose(Func<Task<IComparable>> make)\n    {\n        return \"comparable\";\n    }\n\n"
        + "    private static string Choose(Func<Task<IFormattable>> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Prefer(Func<IFormattable> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Prefer(Func<IComparable> make)\n    {\n        return \"comparable\";\n    }\n\n"
        + "    private static string Mix(Func<string> make, long count)\n    {\n        return \"string\";\n    }\n\n"
        + "    private static string Mix(Func<IFormattable> make, int count)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Both(Func<object> first, Func<object> second)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Both(Func<IFormattable> first, Func<IFormattable> second)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    [System.Runtime.CompilerServices.InterpolatedStringHandler]\n    public struct Line\n    {\n        public Line(int literalLength, int formattedCount)\n        {\n        }\n\n        public void AppendLiteral(string value)\n        {\n        }\n\n        public void AppendFormatted<T>(T value)\n        {\n        }\n\n        public static implicit operator Line(string value) => default;\n    }\n\n"
        + "    private static string Write(Line line)\n    {\n        return \"line\";\n    }\n\n"
        + "    private static string WriteAll(params Line[] lines)\n    {\n        return \"lines\";\n    }\n\n"
        + "    public readonly struct Gate\n    {\n        public static Gate operator /(Gate left, Line right) => left;\n    }\n\n"
        + "    public readonly struct Wrapper<T>\n    {\n        public static implicit operator Wrapper<T>(string text) => default;\n    }\n\n"
        + "    public sealed class Bag : System.Collections.IEnumerable\n    {\n        public void Add(object item)\n        {\n        }\n\n"
        + "        public void Add(IFormattable item)\n        {\n        }\n\n"
        + "        public System.Collections.IEnumerator GetEnumerator() => throw new NotSupportedException();\n    }\n\n"
        + "    public class Base\n    {\n        public Base(Func<object> make)\n        {\n        }\n\n"
        + "        public Base(Func<IFormattable> make)\n        {\n        }\n    }\n\n"
        + "    public class Chooser\n    {\n        public Chooser(Func<IComparable> make)\n        {\n        }\n\n"
        + "        public Chooser(Func<IFormattable> make)\n        {\n        }\n    }\n\n"
        + "    public readonly record struct Route(string Kind)\n    {\n"
        + "        public static Route operator /(Route left, object right) => new(\"object\");\n\n"
        + "        public static Route operator /(Route left, IFormattable right) => new(\"formattable\");\n    }\n}\n";

    /// <summary>
    /// Verifies pieces stay as written when one is not a plain string, they are split over lines or separated by a
    /// comment, or merging would let an escape run into the next piece.
    /// </summary>
    /// <param name="statements">A method body that must report nothing.</param>
    [Theory]
    [InlineData("return \"first \"\n    + \"second\";")]
    [InlineData("return @\"first \" + \"second\";")]
    [InlineData("return \"\"\"first \"\"\" + \"second\";")]
    [InlineData("return name + \"second\";")]
    [InlineData("return \"\\x1\" + \"2\";")]
    [InlineData("return \"first \" /* joined */ + \"second\";")]
    public async Task KeepsOtherConcatenations(string statements)
    {
        Assert.Empty(await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(), Wrap(statements)));
    }

    /// <summary>
    /// Verifies nothing is reported where the merged string would convert differently from the pieces and so change
    /// what a member returns, or which method, constructor, or operator it is passed to: a lambda's return, async or
    /// not, in a member returning object, a field initializer, or a constructor initializer, a conditional with an
    /// IFormattable branch, whose type the string would change, a switch expression with an IFormattable arm passed to
    /// a method, an addition of interpolated strings and an argument passed to a method taking an interpolated string
    /// handler, a handler that also converts from a string, which would take the merged string through its own
    /// conversion, as an argument, a params argument, an operand, a variable, an element of a collection or an array,
    /// or what an iterator yields, an addition of interpolated strings a handler takes whose texts would meet where the
    /// pieces join, also across an empty piece, as part of a longer addition, in parentheses or not, as an argument, a
    /// params argument, a cast to the handler's type, a variable's initializer, an assignment, a return, what an
    /// iterator yields, an element of a collection, a branch of a conditional, or an operator's operand, which the
    /// handler would take in one call instead of two, a collection initializer's Add, an operator, and a call, a new, a
    /// constructor initializer, or a primary constructor base the string would make ambiguous, also returned by a
    /// lambda, async or not, in a member or a field initializer, whichever overload is declared first, and returned by
    /// a lambda as a string to a call that would become ambiguous; and a merge passed as an argument to anything but a
    /// method call or a new that names its type, which the rule never reported: an indexer key, a target-typed new, a
    /// constructor initializer, an attribute, or a tuple.
    /// </summary>
    /// <param name="written">A member that must report nothing.</param>
    [Theory]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() => $\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() =>\n        {\n            return $\"{name}\" + \"!\";\n        });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(async () =>\n        {\n            await Task.Yield();\n\n            return $\"{name}\" + \"!\";\n        });\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        object value = ready ? $\"{name}\" + \"!\" : (IFormattable)1.5;\n\n        return value;\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        return Pick(ready ? $\"{name}\" + \"!\" : (IFormattable)1.5);\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        return Pick(ready switch { true => $\"{name}\" + \"!\", false => (IFormattable)1.5 });\n    }")]
    [InlineData("    public static object Run(string name, bool ready, DayOfWeek day)\n    {\n        Debug.Assert(ready, ($\"{name}\" + \"!\") + $\"{day}\");\n\n        return name;\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        Debug.Assert(ready, $\"{name}\" + \"!\");\n\n        return name;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Bag { $\"{name}\" + \"!\" };\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Route(\"root\") / ($\"{name}\" + \"!\");\n    }")]
    [InlineData("    private static readonly string Label = Pick(() => $\"{Name}\" + \"!\");")]
    [InlineData("    public sealed class Derived : Base\n    {\n        public Derived(string name)\n            : base(() => $\"{name}\" + \"!\")\n        {\n        }\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() => $\"{name}\" + \"!\", 1);\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(() => $\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Prefer(() => $\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(() =>\n        {\n            return $\"{name}\" + \"!\";\n        });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(async () =>\n        {\n            await Task.Yield();\n\n            return $\"{name}\" + \"!\";\n        });\n    }")]
    [InlineData("    private static readonly string Label = Choose(() => $\"{Name}\" + \"!\");")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Chooser(() => $\"{name}\" + \"!\");\n    }")]
    [InlineData("    public sealed class Derived : Chooser\n    {\n        public Derived(string name)\n            : base(() => $\"{name}\" + \"!\")\n        {\n        }\n    }")]
    [InlineData("    public sealed class Derived(string name) : Chooser(() => $\"{name}\" + \"!\");")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line line = $\"{name}\" + \"!\";\n\n        return line;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line[] lines = [$\"{name}\" + \"!\"];\n\n        return lines;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line[] lines = new Line[] { $\"{name}\" + \"!\" };\n\n        return lines;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return WriteAll($\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Gate() / ($\"{name}\" + \"!\");\n    }")]
    [InlineData("    public static System.Collections.Generic.IEnumerable<Line> Lines(string name)\n    {\n        yield return $\"{name}\" + \"!\";\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Mix(() =>\n        {\n            return $\"{name}\" + \"!\";\n        }, 1);\n    }")]
    [InlineData("    public static object Run(string name, int count)\n    {\n        System.Collections.Generic.Dictionary<string, int> counts = new();\n\n        counts[$\"{name}\" + \"!\"] = count;\n\n        return counts;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        System.Text.StringBuilder builder = new($\"{name}\" + \"!\");\n\n        return builder;\n    }")]
    [InlineData("    public class Named\n    {\n        public Named(string name)\n        {\n        }\n    }\n\n    public sealed class Derived : Named\n    {\n        public Derived(string name)\n            : base($\"{name}\" + \"!\")\n        {\n        }\n    }")]
    [InlineData("    private const string Prefix = \"old\";\n\n    [Obsolete($\"{Prefix}\" + \"!\")]\n    public static void Run()\n    {\n    }")]
    [InlineData("    public static object Run(string name, int count)\n    {\n        (string, int) pair = ($\"{name}\" + \"!\", count);\n\n        return pair;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name}x\" + $\"y{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name}x\" + $\"\" + $\"y{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write(($\"{name}x\" + $\"y{name}\") + $\"{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name}x\" + $\"y{name}\" + ($\"{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name}\" + ($\"{name}x\" + $\"y{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write((Line)($\"{name}x\" + $\"y{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line line = $\"{name}x\" + $\"y{name}\";\n\n        return line;\n    }")]
    [InlineData("    public static Line Run(string name)\n    {\n        return $\"{name}x\" + $\"y{name}\";\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Gate() / ($\"{name}x\" + $\"y{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line line;\n\n        line = $\"{name}x\" + $\"y{name}\";\n\n        return line;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return WriteAll($\"{name}x\" + $\"y{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line[] lines = [$\"{name}x\" + $\"y{name}\"];\n\n        return lines;\n    }")]
    [InlineData("    public static System.Collections.Generic.IEnumerable<Line> Lines(string name)\n    {\n        yield return $\"{name}x\" + $\"y{name}\";\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        Line line = ready ? $\"{name}x\" + $\"y{name}\" : default(Line);\n\n        return line;\n    }")]
    public async Task KeepsWhatTheStringWouldConvertTo(string written)
    {
        string source = Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal);

        Assert.Empty(await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(), source));
    }

    /// <summary>
    /// Verifies a statement of more merges than are made one at a time has every merge made around one that must stay,
    /// in the half of the statement before it and in the half it stands in.
    /// </summary>
    [Fact]
    public async Task MakesEveryMergeAroundOneLeftAloneInALongStatement()
    {
        string kept = "Pick(() => $\"{name}\" + \"!\")";
        string written = JoinedWithPrints(before: 10, kept, after: 9, merged: false);

        string rewritten = await CodeFixTestHarness.FixLiteralConcatenations(written, fixAll: true);

        Assert.Equal(JoinedWithPrints(before: 10, kept, after: 9, merged: true), rewritten);
    }

    /// <summary>
    /// Verifies that of two merges that change a binding only together, one ending the first half of a long statement
    /// and one starting the second, the first is made and the second is left alone.
    /// </summary>
    [Fact]
    public async Task MakesTheFirstOfTwoMergesAcrossTheHalvesOfALongStatement()
    {
        string pair = "Both(() => $\"{name}\" + \"a\", () => $\"{name}\" + \"b\")";
        string written = JoinedWithPrints(before: 11, pair, after: 11, merged: false);

        string rewritten = await CodeFixTestHarness.FixLiteralConcatenations(written, fixAll: true);

        string firstMade = "Both(() => $\"{name}a\", () => $\"{name}\" + \"b\")";

        Assert.Equal(JoinedWithPrints(before: 11, firstMade, after: 11, merged: true), rewritten);
    }

    /// <summary>
    /// Verifies Fix All is offered in a document, a project, a solution, and the member or the type around a merge.
    /// </summary>
    [Fact]
    public void OffersFixAllInEveryScope()
    {
        FixAllScope[] expected = [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution, FixAllScope.ContainingMember, FixAllScope.ContainingType];

        Assert.Equal(expected, new LiteralConcatenationCodeFixProvider().GetFixAllProvider().GetSupportedFixAllScopes());
    }

    /// <summary>
    /// Verifies a merge beside a merge with another in one of its holes is reported too, since it is checked with the
    /// outer merge and not with the one inside it.
    /// </summary>
    [Fact]
    public async Task ReportsAMergeBesideOneInsideAnother()
    {
        string written = Wrap(statements: "return Print($\"{$\"{name}\" + \"a\"}\" + \"!\") + Print($\"{count}\" + \"?\");");

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(), written);

        Assert.Equal(expected: 3, reported.Length);
    }

    /// <summary>
    /// Verifies a merge and the merge in one of its holes are both reported, since the hole takes a string from either
    /// and so neither changes what stands around the other.
    /// </summary>
    [Fact]
    public async Task ReportsAMergeInsideAnother()
    {
        string written = Wrap(statements: "return $\"{$\"{name}\" + \"a\"}\" + \"!\";");

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(), written);

        Assert.Equal(expected: 2, reported.Length);
    }

    /// <summary>
    /// Verifies a merge, the merge in its hole, and the merge in that one's hole are all reported, each level checked
    /// apart from the merges that hold it.
    /// </summary>
    [Fact]
    public async Task ReportsEveryMergeTwoLevelsDeep()
    {
        string written = "    public static object Run(string name)\n    {\n        return $\"{$\"{$\"{name}\" + \"a\"}\" + \"b\"}\" + \"c\";\n    }";

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(),
            Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal));

        Assert.Equal(expected: 3, reported.Length);
    }

    /// <summary>
    /// Verifies a merge in a hole of another is left alone where it would change a call in that hole, and the merge
    /// around it is still reported.
    /// </summary>
    [Fact]
    public async Task ReportsTheMergeAroundOneLeftAlone()
    {
        string written = "    public static object Run(string name)\n    {\n        return Print($\"{Pick(() => $\"{name}\" + \"!\")}\" + \"?\");\n    }";
        string source = Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal);

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new LiteralConcatenationAnalyzer(), source);

        TextSpan span = Assert.Single(reported).Location.SourceSpan;

        Assert.Equal(expected: "$\"{Pick(() => $\"{name}\" + \"!\")}\" + \"?\"", source[span.Start..span.End]);
    }

    /// <summary>
    /// Verifies the fix for one merge of a group is offered and made by itself, the others left as written.
    /// </summary>
    [Fact]
    public async Task WritesOneMergeOfSeveral()
    {
        string written = Wrap(statements: "return Print($\"{name}\" + \"!\") + Print($\"{count}\" + \"?\");");

        string rewritten = await CodeFixTestHarness.FixDiagnostic(written,
            new LiteralConcatenationAnalyzer(),
            new LiteralConcatenationCodeFixProvider(),
            position: 1);

        Assert.Equal(Wrap(statements: "return Print($\"{name}\" + \"!\") + Print($\"{count}?\");"), rewritten);
    }

    /// <summary>
    /// Verifies literals and interpolated strings merge with their escapes and holes as written, braces from a literal
    /// doubled inside an interpolated string, every piece of a longer run, an argument, the leading pieces of an
    /// addition that goes on with another operand, pieces in a checked or null-forgiving expression, which binds as the
    /// string in it, interpolated strings whose texts meet where they join, which no handler takes, and a run in a hole
    /// of another, also two levels deep, which Fix All merges before the runs around it.
    /// </summary>
    /// <param name="written">The statements as written.</param>
    /// <param name="expected">The statements after the fix.</param>
    [Theory]
    [InlineData("return \"first \" + \"second\\n\";", "return \"first second\\n\";")]
    [InlineData("return $\"{name} has \" + $\"{count} items\";", "return $\"{name} has {count} items\";")]
    [InlineData("return \"{\" + $\"{name}\" + \"}\";", "return $\"{{{name}}}\";")]
    [InlineData("return \"a\" + \"b\" + \"c\";", "return \"abc\";")]
    [InlineData("return Print($\"{name}\" + $\" and {count}\");", "return Print($\"{name} and {count}\");")]
    [InlineData("return \"count: \" + \"total \" + count;", "return \"count: total \" + count;")]
    [InlineData("return $\"{name}\" + \"!\";", "return $\"{name}!\";")]
    [InlineData("return checked($\"{name}\" + \"!\");", "return checked($\"{name}!\");")]
    [InlineData("return ($\"{name}\" + \"!\")!;", "return ($\"{name}!\")!;")]
    [InlineData("return $\"{$\"{name}\" + \"a\"}\" + \"!\";", "return $\"{$\"{name}a\"}!\";")]
    [InlineData("return $\"{$\"{$\"{name}\" + \"a\"}\" + \"b\"}\" + \"c\";", "return $\"{$\"{$\"{name}a\"}b\"}c\";")]
    [InlineData("return $\"{name} is \" + $\"ready on {count}\";", "return $\"{name} is ready on {count}\";")]
    public async Task WritesPiecesAsOneString(string written, string expected)
    {
        Assert.Equal(Wrap(expected), await CodeFixTestHarness.FixLiteralConcatenations(Wrap(written), fixAll: true));
    }

    /// <summary>
    /// Verifies interpolated strings still merge where nothing around them converts differently: passed to a method
    /// with one overload inside a lambda passed to an overloaded one, returned by a lambda whose delegate type is
    /// written out, in a lambda in a field initializer, in an attribute argument, in a parameter's default value, of a
    /// method or a record, and as a handler that also converts from a string, where every piece is an interpolated
    /// string and a hole stands where the pieces join, so the handler is called the same way, and as what a generic
    /// local function returns, a type built with its type parameter that converts from a string the same way before and
    /// after, and in a hole of a string a handler takes, which takes the hole's value and not its texts; and that of
    /// two merges that change a binding only together, the first is made and the second is left alone, also in the hole
    /// of a merge left alone or made.
    /// </summary>
    /// <param name="written">The member as written.</param>
    /// <param name="expected">The member after the fix.</param>
    [Theory]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() => Print($\"{name}\" + \"!\"));\n    }",
        "    public static object Run(string name)\n    {\n        return Pick(() => Print($\"{name}!\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Func<string> make = () => $\"{name}\" + \"!\";\n\n        return make();\n    }",
        "    public static object Run(string name)\n    {\n        Func<string> make = () => $\"{name}!\";\n\n        return make();\n    }")]
    [InlineData("    private static readonly Func<string> Make = () => $\"{Name}\" + \"!\";",
        "    private static readonly Func<string> Make = () => $\"{Name}!\";")]
    [InlineData("    public static object Run(string name, bool ready, DayOfWeek day)\n    {\n        Debug.Assert(ready, ($\"{name}\" + \"!\") + ($\"{day}\" + \"?\"));\n\n        return name;\n    }",
        "    public static object Run(string name, bool ready, DayOfWeek day)\n    {\n        Debug.Assert(ready, ($\"{name}!\") + ($\"{day}\" + \"?\"));\n\n        return name;\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        Debug.Assert(ready, $\"{$\"{name}x\" + $\"y{name}\"}!\");\n\n        return name;\n    }",
        "    public static object Run(string name, bool ready)\n    {\n        Debug.Assert(ready, $\"{$\"{name}xy{name}\"}!\");\n\n        return name;\n    }")]
    [InlineData("    private const string Prefix = \"old\";\n\n    [Obsolete($\"{Prefix}\" + \" is gone, use \" + nameof(Prefix))]\n    public static void Run()\n    {\n    }",
        "    private const string Prefix = \"old\";\n\n    [Obsolete($\"{Prefix} is gone, use \" + nameof(Prefix))]\n    public static void Run()\n    {\n    }")]
    [InlineData("    private const string Prefix = \"old\";\n\n    public static string Describe(string text = $\"{Prefix}\" + \"!\") => text;",
        "    private const string Prefix = \"old\";\n\n    public static string Describe(string text = $\"{Prefix}!\") => text;")]
    [InlineData("    private const string Prefix = \"old\";\n\n    public sealed record Item(string Text = $\"{Prefix}\" + \"!\");",
        "    private const string Prefix = \"old\";\n\n    public sealed record Item(string Text = $\"{Prefix}!\");")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write($\"{name} \" + $\"{name}!\");\n    }",
        "    public static object Run(string name)\n    {\n        return Write($\"{name} {name}!\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Wrapper<T> Make<T>() => $\"{name}\" + \"!\";\n\n        return Make<int>();\n    }",
        "    public static object Run(string name)\n    {\n        Wrapper<T> Make<T>() => $\"{name}!\";\n\n        return Make<int>();\n    }")]
    [InlineData("    public static object Run(string name, string day)\n    {\n        return Pick(() => $\"{Both(() => $\"{name}\" + \"!\", () => $\"{day}\" + \"?\")}\" + \".\");\n    }",
        "    public static object Run(string name, string day)\n    {\n        return Pick(() => $\"{Both(() => $\"{name}!\", () => $\"{day}\" + \"?\")}\" + \".\");\n    }")]
    [InlineData("    public static object Run(string name, string day)\n    {\n        return Print($\"{Both(() => $\"{name}\" + \"!\", () => $\"{day}\" + \"?\")}\" + \".\");\n    }",
        "    public static object Run(string name, string day)\n    {\n        return Print($\"{Both(() => $\"{name}!\", () => $\"{day}\" + \"?\")}.\");\n    }")]
    public async Task WritesPiecesAsOneStringInAMember(string written, string expected)
    {
        string source = Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal);

        string rewritten = await CodeFixTestHarness.FixLiteralConcatenations(source, fixAll: true);

        Assert.Equal(Type.Replace(oldValue: "MEMBER", expected, StringComparison.Ordinal), rewritten);
    }

    // A member returning strings joined with +: calls of Print with a merge, the call given, and more calls of Print,
    // each Print merge written as one string where merged.
    private static string JoinedWithPrints(int before, string middle, int after, bool merged)
    {
        IEnumerable<string> prints = Enumerable.Range(start: 0, before + after)
            .Select(index => index.ToString(CultureInfo.InvariantCulture))
            .Select(number => merged ? "Print($\"{name}" + number + "\")" : "Print($\"{name}\" + \"" + number + "\")");

        string[] calls = [.. prints.Take(before), middle, .. prints.Skip(before)];
        string member = "    public static object Run(string name)\n    {\n        return " + string.Join(separator: " + ", calls) + ";\n    }";

        return Type.Replace(oldValue: "MEMBER", member, StringComparison.Ordinal);
    }

    private static string Wrap(string statements)
    {
        return Method.Replace(oldValue: "BODY",
            Regex.Replace(statements, pattern: "^(?=.)", replacement: "        ", RegexOptions.Multiline),
            StringComparison.Ordinal);
    }
}
