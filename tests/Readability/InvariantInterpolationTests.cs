using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

using NetAgents.Analyzers.CodeFixes.Readability;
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
        + "    private static void Invoke(Action action)\n    {\n    }\n\n"
        + "    private static void Start(Func<System.Threading.Tasks.Task> action)\n    {\n    }\n\n"
        + "    private static string Pick(object value)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(IFormattable value)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private static string Pick(Func<object> make)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Pick(Func<IFormattable> make)\n    {\n        return \"formattable\";\n    }\n\n"
        + "    private sealed class Box\n    {\n        public Box(Func<object> make)\n        {\n        }\n\n"
        + "        public Box(Func<IFormattable> make)\n        {\n        }\n    }\n}\n";

    private const string Type = "using System;\nusing System.Collections.Generic;\nusing System.Globalization;\nusing System.Threading.Tasks;\n\n"
        + "public static class ExampleType\n{\n    private static readonly string Name = \"example\";\n\nMEMBER\n\n"
        + "    private static string Both(Func<object> first, Func<object> second)\n    {\n        return \"object\";\n    }\n\n"
        + "    private static string Both(Func<IFormattable> first, Func<IFormattable> second)\n    {\n        return \"formattable\";\n    }\n\n"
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
        + "    public sealed class Table\n    {\n        public string this[Func<object> key] { get => \"object\"; set { } }\n\n"
        + "        public string this[Func<IFormattable> key] { get => \"formattable\"; set { } }\n    }\n\n"
        + "    public readonly record struct Route(string Kind)\n    {\n"
        + "        public static Route operator /(Route left, object right) => new(\"object\");\n\n"
        + "        public static Route operator /(Route left, IFormattable right) => new(\"formattable\");\n    }\n}\n";

    /// <summary>
    /// Verifies the call stays where a hole holds a number, a date, or a value of unknown type, where the provider is
    /// another culture, where a comment sits outside the string, where the string alone would bind its call to an
    /// interpolated string handler, where the call is an indexer key, a tuple element, or an argument of a target-typed
    /// new, which the rule never reported, and where the call's value is thrown away, as a statement, a for loop's
    /// iterator, or the expression body of a local function or lambda that returns nothing, whether the lambda is
    /// stored, cast, or passed to a method, async or not, since the string alone is no statement.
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
    [InlineData("System.Collections.Generic.Dictionary<string, int> counts = new();\n\ncounts[string.Create(CultureInfo.InvariantCulture, $\"{name}\")] = count;\n\nreturn name;")]
    [InlineData("var (text, other) = (string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"), count);\n\nreturn text;")]
    [InlineData("System.Text.StringBuilder builder = new(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n\nreturn builder.ToString();")]
    [InlineData("string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\nreturn name;")]
    [InlineData("void Log() => string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\nLog();\n\nreturn name;")]
    [InlineData("for (int index = 0; index < 1; index++, string.Create(CultureInfo.InvariantCulture, $\"{name}\"))\n{\n}\n\nreturn name;")]
    [InlineData("Action log = () => string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\nlog();\n\nreturn name;")]
    [InlineData("Invoke(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n\nreturn name;")]
    [InlineData("Start(async () => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n\nreturn name;")]
    [InlineData("object log = (Action)(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n\nreturn name;")]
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
    /// IFormattable, in a generic local function too.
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
    [InlineData("string Make<T>(T value) => Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n\nreturn Make(count);")]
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
    /// Verifies nothing is reported where the string alone would convert differently from the call and so change what a
    /// member returns, or which method, constructor, indexer, or operator it is passed to: a lambda's return, async or
    /// not, in a member returning object, a constructor initializer, a primary constructor base, or a field
    /// initializer, an indexer in an object initializer, a collection initializer's Add, an operator, a switch
    /// expression with an IFormattable arm passed to a method, a conditional with an IFormattable branch, whose type
    /// the string would change, a handler that also converts from a string, which would take the string through its own
    /// conversion, as an argument, a params argument, an operand, a variable, an element of a collection, or what an
    /// iterator yields, and a call, a new, a constructor initializer, or a primary constructor base the string would
    /// make ambiguous, also returned by a lambda, async or not, in a member or a field initializer, whichever overload
    /// is declared first, and returned by a lambda as a string to a call that would become ambiguous; and a call that
    /// is the expression body of a method returning nothing, where the string alone would be no statement.
    /// </summary>
    /// <param name="written">A member that must report nothing.</param>
    [Theory]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() =>\n        {\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(async () =>\n        {\n            await Task.Yield();\n\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Table table = new() { [() => string.Create(CultureInfo.InvariantCulture, $\"{name}\")] = \"set\" };\n\n        return table;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Bag { string.Create(CultureInfo.InvariantCulture, $\"{name}\") };\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Route(\"root\") / string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        object value = ready ? string.Create(CultureInfo.InvariantCulture, $\"{name}\") : (IFormattable)1.5;\n\n        return value;\n    }")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        return Pick(ready switch { true => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), false => (IFormattable)1.5 });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), 1);\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Prefer(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(() =>\n        {\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        });\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Choose(async () =>\n        {\n            await Task.Yield();\n\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        });\n    }")]
    [InlineData("    private static readonly string Label = Choose(() => string.Create(CultureInfo.InvariantCulture, $\"{Name}\"));")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Chooser(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n    }")]
    [InlineData("    public sealed class Derived : Chooser\n    {\n        public Derived(string name)\n            : base(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"))\n        {\n        }\n    }")]
    [InlineData("    public sealed class Derived(string name) : Chooser(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"));")]
    [InlineData("    public static object Run(string name)\n    {\n        return Write(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line line = string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n        return line;\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        Line[] lines = [string.Create(CultureInfo.InvariantCulture, $\"{name}\")];\n\n        return lines;\n    }")]
    [InlineData("    public static IEnumerable<Line> Lines(string name)\n    {\n        yield return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return Mix(() =>\n        {\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        }, 1);\n    }")]
    [InlineData("    public sealed class Derived : Base\n    {\n        public Derived(string name)\n            : base(() =>\n            {\n                return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n            })\n        {\n        }\n    }")]
    [InlineData("    public sealed class Derived(string name) : Base(() =>\n    {\n        return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n    });")]
    [InlineData("    private static readonly string Label = Pick(() =>\n    {\n        return string.Create(CultureInfo.InvariantCulture, $\"{Name}\");\n    });")]
    [InlineData("    public static void Log(string name) => string.Create(CultureInfo.InvariantCulture, $\"{name}\");")]
    [InlineData("    public static object Run(string name)\n    {\n        return WriteAll(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n    }")]
    [InlineData("    public static object Run(string name)\n    {\n        return new Gate() / string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n    }")]
    public async Task KeepsWhatTheStringWouldConvertTo(string written)
    {
        string source = Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal);

        Assert.Empty(await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), source));
    }

    /// <summary>
    /// Verifies Fix All is offered in a document, a project, a solution, and the member or the type around a call.
    /// </summary>
    [Fact]
    public void OffersFixAllInEveryScope()
    {
        FixAllScope[] expected = [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution, FixAllScope.ContainingMember, FixAllScope.ContainingType];

        Assert.Equal(expected, new InvariantInterpolationCodeFixProvider().GetFixAllProvider().GetSupportedFixAllScopes());
    }

    /// <summary>
    /// Verifies a call beside a call with another in one of its holes is reported too, since it is checked with the
    /// outer call and not with the one inside it.
    /// </summary>
    [Fact]
    public async Task ReportsACallBesideOneInsideAnother()
    {
        string written = Wrap(statements: "return Print(string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{name}\")} is ready\")) + Print(string.Create(CultureInfo.InvariantCulture, $\"{day}\"));");

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), written);

        Assert.Equal(expected: 3, reported.Length);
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
    /// Verifies a call, the call in its string's hole, and the call in that one's hole are all reported, each level
    /// checked apart from the calls that hold it.
    /// </summary>
    [Fact]
    public async Task ReportsEveryCallTwoLevelsDeep()
    {
        string written = "    public static object Run(string name)\n    {\n        return string.Create(CultureInfo.InvariantCulture, "
            + "$\"{string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{name}\")}a\")}b\");\n    }";

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(),
            Type.Replace(oldValue: "MEMBER", written, StringComparison.Ordinal));

        Assert.Equal(expected: 3, reported.Length);
    }

    /// <summary>
    /// Verifies a call in a hole of another is left alone where its string would change a call in that hole, and the
    /// call around it is still reported.
    /// </summary>
    [Fact]
    public async Task ReportsTheCallAroundOneLeftAlone()
    {
        string written = Wrap(statements: "return Print(string.Create(CultureInfo.InvariantCulture, $\"{Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"))}\"));");

        Diagnostic[] reported = await AnalyzerTestHarness.Analyze(new InvariantInterpolationAnalyzer(), written);

        TextSpan span = Assert.Single(reported).Location.SourceSpan;

        Assert.Equal(expected: "string.Create(CultureInfo.InvariantCulture, $\"{Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"))}\")", written[span.Start..span.End]);
    }

    /// <summary>
    /// Verifies the fix for one call of a group is offered and made by itself, the others left as written.
    /// </summary>
    [Fact]
    public async Task WritesOneStringOfSeveral()
    {
        string written = Wrap(statements: "return Print(string.Create(CultureInfo.InvariantCulture, $\"{name}\")) + Print(string.Create(CultureInfo.InvariantCulture, $\"{day}\"));");

        string rewritten = await CodeFixTestHarness.FixDiagnostic(written,
            new InvariantInterpolationAnalyzer(),
            new InvariantInterpolationCodeFixProvider(),
            position: 1);

        Assert.Equal(Wrap(statements: "return Print(string.Create(CultureInfo.InvariantCulture, $\"{name}\")) + Print($\"{day}\");"), rewritten);
    }

    /// <summary>
    /// Verifies the string is written alone when its holes hold strings, enumerations, nullable ones included, a bool,
    /// a char, or a Guid, with format clauses kept, whether the call is a value, an argument, assigned to a discard,
    /// in a checked or null-forgiving expression, which binds as the call in it, split over lines, or names its
    /// arguments; where it is joined to a literal, joined to an interpolated string that
    /// no handler overload can take, returned by a lambda or a local function, generic or not, passed to a local
    /// function, or a branch of a conditional or switch expression, none of which changes what a call around it binds
    /// to; that of two calls safe to unwrap only one at a time, whether in one statement or returned by one lambda, the
    /// first is unwrapped; and that a call inside another's string is unwrapped too, after it, also two levels deep.
    /// </summary>
    /// <param name="written">The statements as written.</param>
    /// <param name="expected">The statements after the fix.</param>
    [Theory]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");", "return $\"{name} is ready\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"ready\");", "return $\"ready\";")]
    [InlineData("return checked(string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));", "return checked($\"{name} is ready\");")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\")!;", "return $\"{name} is ready\"!;")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{day} or {rest}\");", "return $\"{day} or {rest}\";")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{ready} {letter} {identifier:N}\");",
        "return $\"{ready} {letter} {identifier:N}\";")]
    [InlineData("return Print(string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));", "return Print($\"{name} is ready\");")]
    [InlineData("throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture, $\"{name} failed\"));",
        "throw new InvalidOperationException($\"{name} failed\");")]
    [InlineData("_ = string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\nreturn name;", "_ = $\"{name}\";\n\nreturn name;")]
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
    [InlineData("return Pick(() =>\n{\n    if (ready)\n        return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n    return string.Create(CultureInfo.InvariantCulture, $\"{name}!\");\n});",
        "return Pick(() =>\n{\n    if (ready)\n        return $\"{name}\";\n\n    return string.Create(CultureInfo.InvariantCulture, $\"{name}!\");\n});")]
    [InlineData("return Pick(() => Print(string.Create(CultureInfo.InvariantCulture, $\"{name}\")));", "return Pick(() => Print($\"{name}\"));")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{name}\")} is ready\");",
        "return $\"{$\"{name}\"} is ready\";")]
    [InlineData("string Shout(string text) => text;\n\nreturn Shout($\"{name} is \" + string.Create(CultureInfo.InvariantCulture, $\"{day}\"));",
        "string Shout(string text) => text;\n\nreturn Shout($\"{name} is \" + $\"{day}\");")]
    [InlineData("object Make() => string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");\n\nreturn (string)Make();",
        "object Make() => $\"{name} is ready\";\n\nreturn (string)Make();")]
    [InlineData("Tuple<T, string> Pair<T>(T value) => Tuple.Create(value, string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));\n\nreturn Pair(count).Item2;",
        "Tuple<T, string> Pair<T>(T value) => Tuple.Create(value, $\"{name} is ready\");\n\nreturn Pair(count).Item2;")]
    [InlineData("Tuple<T, string> Pair<T>(T value)\n{\n    return Tuple.Create(value, string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\"));\n}\n\nreturn Pair(count).Item2;",
        "Tuple<T, string> Pair<T>(T value)\n{\n    return Tuple.Create(value, $\"{name} is ready\");\n}\n\nreturn Pair(count).Item2;")]
    [InlineData("Func<string> make = () =>\n{\n    return string.Create(CultureInfo.InvariantCulture, $\"{name} is ready\");\n};\n\nreturn make();",
        "Func<string> make = () =>\n{\n    return $\"{name} is ready\";\n};\n\nreturn make();")]
    [InlineData("Func<string> make = () =>\n{\n    string Shout(string text) => text;\n\n    return Shout(string.Create(CultureInfo.InvariantCulture, $\"{name}\"));\n};\n\nreturn make();",
        "Func<string> make = () =>\n{\n    string Shout(string text) => text;\n\n    return Shout($\"{name}\");\n};\n\nreturn make();")]
    [InlineData("return string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{string.Create(CultureInfo.InvariantCulture, $\"{name}\")}a\")}b\");",
        "return $\"{$\"{$\"{name}\"}a\"}b\";")]
    public async Task WritesTheStringAlone(string written, string expected)
    {
        Assert.Equal(Wrap(expected), await CodeFixTestHarness.FixInvariantInterpolations(Wrap(written), fixAll: true));
    }

    /// <summary>
    /// Verifies the string is written alone where no statement stands around the call: in an expression-bodied
    /// property, method, or accessor, and in the initializer of a field or a property; and where a statement is bound
    /// with what holds it: a lambda's return or a local function's return or yield in a member returning object, and a
    /// statement in a lambda in a field initializer, a property initializer, a constructor initializer, or a primary
    /// constructor base, whose string converts as the call did; an arm of a switch expression with an IFormattable arm,
    /// which, unlike a conditional, keeps the string's type; what a generic local function returns as a type built with
    /// its type parameter that converts from a string the same way before and after; that of two calls in the hole of a
    /// call left alone that change a binding only together, the first is unwrapped; and that Fix All leaves a member
    /// marked as generated, which the rule does not report, as written.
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
    [InlineData("    public static object Run(string name)\n    {\n        Func<string> make = () =>\n        {\n            return string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n        };\n\n        return make();\n    }",
        "    public static object Run(string name)\n    {\n        Func<string> make = () =>\n        {\n            return $\"{name}\";\n        };\n\n        return make();\n    }")]
    [InlineData("    public static object Run()\n    {\n        string Describe()\n        {\n            return string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");\n        }\n\n        return Describe();\n    }",
        "    public static object Run()\n    {\n        string Describe()\n        {\n            return $\"{Name} is ready\";\n        }\n\n        return Describe();\n    }")]
    [InlineData("    public static object Run()\n    {\n        IEnumerable<string> Lines()\n        {\n            yield return string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");\n        }\n\n        return Lines();\n    }",
        "    public static object Run()\n    {\n        IEnumerable<string> Lines()\n        {\n            yield return $\"{Name} is ready\";\n        }\n\n        return Lines();\n    }")]
    [InlineData("    public static readonly Func<string> Make = () =>\n    {\n        string text = string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");\n\n        return text;\n    };",
        "    public static readonly Func<string> Make = () =>\n    {\n        string text = $\"{Name} is ready\";\n\n        return text;\n    };")]
    [InlineData("    public static Func<string> Make { get; } = () =>\n    {\n        string text = string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");\n\n        return text;\n    };",
        "    public static Func<string> Make { get; } = () =>\n    {\n        string text = $\"{Name} is ready\";\n\n        return text;\n    };")]
    [InlineData("    public sealed class Derived : Base\n    {\n        public Derived(string name)\n            : base(() =>\n            {\n                string text = string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n                return text;\n            })\n        {\n        }\n    }",
        "    public sealed class Derived : Base\n    {\n        public Derived(string name)\n            : base(() =>\n            {\n                string text = $\"{name}\";\n\n                return text;\n            })\n        {\n        }\n    }")]
    [InlineData("    public sealed class Derived(string name) : Base(() =>\n    {\n        string text = string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n        return text;\n    });",
        "    public sealed class Derived(string name) : Base(() =>\n    {\n        string text = $\"{name}\";\n\n        return text;\n    });")]
    [InlineData("    private static readonly string Label = Pick(() =>\n    {\n        string text = string.Create(CultureInfo.InvariantCulture, $\"{Name}\");\n\n        return text;\n    });",
        "    private static readonly string Label = Pick(() =>\n    {\n        string text = $\"{Name}\";\n\n        return text;\n    });")]
    [InlineData("    public static object Run(string name, bool ready)\n    {\n        object value = ready switch { true => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), false => (IFormattable)1.5 };\n\n        return value;\n    }",
        "    public static object Run(string name, bool ready)\n    {\n        object value = ready switch { true => $\"{name}\", false => (IFormattable)1.5 };\n\n        return value;\n    }")]
    [InlineData("    [System.CodeDom.Compiler.GeneratedCode(\"tool\", \"1.0\")]\n    public static string Generated() => string.Create(CultureInfo.InvariantCulture, $\"{Name}\");\n\n    public static string Label => string.Create(CultureInfo.InvariantCulture, $\"{Name} is ready\");",
        "    [System.CodeDom.Compiler.GeneratedCode(\"tool\", \"1.0\")]\n    public static string Generated() => string.Create(CultureInfo.InvariantCulture, $\"{Name}\");\n\n    public static string Label => $\"{Name} is ready\";")]
    [InlineData("    public static object Run(string name)\n    {\n        Wrapper<T> Make<T>() => string.Create(CultureInfo.InvariantCulture, $\"{name}\");\n\n        return Make<int>();\n    }",
        "    public static object Run(string name)\n    {\n        Wrapper<T> Make<T>() => $\"{name}\";\n\n        return Make<int>();\n    }")]
    [InlineData("    public static object Run(string name, string day)\n    {\n        return Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{Both(() => string.Create(CultureInfo.InvariantCulture, $\"{name}\"), () => string.Create(CultureInfo.InvariantCulture, $\"{day}\"))}\"));\n    }",
        "    public static object Run(string name, string day)\n    {\n        return Pick(() => string.Create(CultureInfo.InvariantCulture, $\"{Both(() => $\"{name}\", () => string.Create(CultureInfo.InvariantCulture, $\"{day}\"))}\"));\n    }")]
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
