using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using HyperText.Css;
using HyperText.Css.ObjectModel;

namespace HyperText.Fuzzer.Styles;

// Changes the rules of a style sheet like an application, and checks that each change only affects
// what it should.
internal sealed class SheetChangeValidator
{
    private const int ChangeCount = 12;

    // One in this many texts consists of random pieces, which are rarely valid.
    private const int RandomTextRatio = 4;
    private const int MaximumPieceCount = 4;

    private static readonly ImmutableArray<string> Declarations =
    [
        "color|red", "margin|1px 2px", "margin-left|3px", "margin-inline-start|4px", "margin-inline|5px", "margin|var(--a)", "padding|inherit", "padding-top|0",
        "border|1px solid red", "border-top-color|blue", "border-width|2px 3px", "border-style|none", "border-image|url(a) 1 / 2 / 3", "border-radius|1px / 2px",
        "background|url(a) no-repeat, red", "background-color|lime", "background-position|1px 2px", "font|bold 12px/1.5 a, b", "font|menu", "font-size|2em", "font-variant|small-caps",
        "all|initial", "all|unset", "direction|rtl", "--a|b", "--A|{ c: d; }", "--a|", "transition|color 1s, left 2s", "animation|a 1s", "grid-area|1 / 2", "grid|auto-flow / 1fr 2fr",
        "overflow|hidden", "overflow-x|auto", "flex|1", "list-style|none", "text-decoration|underline red", "columns|2", "inset|0", "content|'</style>'", "src|url(a)", "font-family|a",
        "syntax|'*'", "inherits|true", "system|cyclic", "result|1px", "size|a4", "white-space|pre", "outline|none", "mask|none", "gap|1px", "place-items|center",
    ];

    private static readonly ImmutableArray<string> Rules =
    [
        "a { }", "a, b > c { color: red; margin: 0 }", "a { color: red; b { top: 0 } left: 0 }", "@media print { a { color: red } }", "@media print { }", "@import 'a.css'", "@layer a, b;", "@layer a { }",
        "@supports (color: red) { a { } }", "@scope (a) { b { } color: red }", "@font-face { font-family: a; src: url(a) }", "@keyframes a { from { top: 0 } to { top: 1px } }", "50% { left: 0 }",
        "@page { margin: 0 }", "@top-left { content: 'a' }", "@property --a { syntax: '*'; inherits: false }", "@function --f() { result: 1 }", "color: red", "color: red; top: 0;", "--a: { }",
        "@namespace n 'b';", "n|a { }", "a { color: red", "a { } b { }", "a { } }", "} a { }", "@position-try --a { top: 0 }", "@counter-style a { symbols: a }", "/* a */ a /* b */ { /* c */ } /* d */",
    ];

    private static readonly ImmutableArray<string> Preludes =
    [
        "a", "a, b", ".c > d", "::before", "print", "(width > 1px)", "a.b", "--a", "'a'", "50%", "from, to", ":first", "url(a) print", "(a) to (b)", "", "a { }", "a; b", "n|a", "& a",
    ];

    private readonly Random _random;
    private readonly CssStyleSheetParser _parser;

    // With a small limit, a value can be too deep for the parser at one place and valid at another.
    private readonly bool _checksValues;

    public SheetChangeValidator(int seed, CssParserContext context, bool checksValues)
    {
        _random = new Random(seed);
        _parser = new CssStyleSheetParser(context);
        _checksValues = checksValues;
    }

    // Returns the first problem, or null if every change has the right result.
    public string? FindProblem(string text)
    {
        var sheet = _parser.Parse(text);
        for (var i = 0; i < ChangeCount; i++)
        {
            if (ApplyChange(sheet) is { } problem)
            {
                return problem;
            }
        }

        return null;
    }

    private string? ApplyChange(StyleSheet sheet)
    {
        var rules = FindAll(sheet);
        var containers = new List<RuleContainer> { sheet };
        containers.AddRange(rules);
        var container = containers[_random.Next(containers.Count)];
        var texts = rules.ToDictionary(static rule => rule, static rule => rule.ToString());

        // The text of a rule contains everything in it, so a change is also one of the rules around
        // it.
        for (var ancestor = container; ancestor is StyleSheetRule rule; ancestor = rule.Parent!)
        {
            texts.Remove(rule);
        }

        var oldText = sheet.ToString();
        var outcome = _random.Next(6) switch
        {
            0 => InsertRule(container),
            1 => RemoveRule(container),
            2 => SetPrelude(container),
            3 => RemoveValue(container),
            _ => SetValue(container),
        };
        var problem = outcome.Problem;
        if (problem is null && !outcome.IsChanged && sheet.ToString() != oldText)
        {
            problem = "The text is a different one although the change was not possible.";
        }

        // The objects have to be the same as after reading the new text.
        problem ??= CompareWithCopy(sheet) ?? FindOtherChange(sheet, texts);
        return problem is null
            ? null
            : $"{outcome.Description}: {problem}\nchanged rule: {container}\nbefore: {oldText}\nafter: {sheet}";
    }

    private Outcome InsertRule(RuleContainer container)
    {
        var count = container.Rules.Length;
        var index = _random.Next(count + 1);
        var text = ChooseText(Rules);
        var rule = container.InsertRule(index, text);
        var isWrong = rule is not null && (container.Rules.Length != count + 1 || container.Rules[index] != rule);
        var problem = isWrong
            ? "The new rule is at another place."
            : null;
        return new Outcome($"insert \"{text}\" at {index}", rule is not null, problem);
    }

    private Outcome RemoveRule(RuleContainer container)
    {
        if (container.Rules.IsEmpty)
        {
            return new Outcome("remove nothing", false, null);
        }

        var index = _random.Next(container.Rules.Length);
        var rule = container.Rules[index];
        var isRemoved = container.RemoveRule(rule);
        var isWrong = isRemoved && (container.Rules.Contains(rule) || rule.Parent is not null);
        var problem = isWrong
            ? "The rule is still there."
            : null;
        return new Outcome($"remove \"{rule}\"", isRemoved, problem);
    }

    private Outcome SetPrelude(RuleContainer container)
    {
        if (container is not StyleSheetRule rule)
        {
            return new Outcome("set nothing", false, null);
        }

        var text = ChooseText(Preludes);
        return new Outcome($"set the prelude \"{text}\"", rule.SetPrelude(text), null);
    }

    private Outcome SetValue(RuleContainer container)
    {
        if (container is not StyleSheetRule { Style: { } style })
        {
            return new Outcome("set nothing", false, null);
        }

        var (name, value) = ChooseDeclaration();
        var isImportant = _random.Next(4) == 0;
        var priority = isImportant
            ? "important"
            : "normal";
        var description = $"set {name} to \"{value}\" ({priority})";
        if (!style.SetValue(name, value, isImportant))
        {
            return new Outcome(description, false, null);
        }

        // The value alone in a rule has the same text. This does not apply to descriptors, which
        // are not possible there. The value can end with a string that is still open.
        var copy = _parser.Parse($"a {{ {name}: {value}");
        var expected = copy.Rules is [{ Style: { } copiedStyle }]
            ? copiedStyle.FindValue(name)
            : null;
        var actual = style.FindValue(name);
        var isWrong = _checksValues && expected is not null && (actual is null || RemoveSpace(actual) != RemoveSpace(expected));
        var problem = isWrong
            ? $"The value is \"{actual}\" instead of \"{expected}\"."
            : null;
        return new Outcome(description, true, problem);
    }

    // White space at the end of an open block disappears.
    private static string RemoveSpace(string text)
    {
        return string.Concat(text.Where(static character => !char.IsWhiteSpace(character)));
    }

    // All other properties keep their values.
    private Outcome RemoveValue(RuleContainer container)
    {
        if (container is not StyleSheetRule { Style: { } style } rule)
        {
            return new Outcome("remove nothing", false, null);
        }

        var declarations = style.Declarations;
        var name = declarations.IsEmpty || _random.Next(2) == 0
            ? ChooseDeclaration().Key
            : declarations[_random.Next(declarations.Length)].Name;
        var description = $"remove {name}";
        var before = FindValues(style);
        if (!style.RemoveValue(name))
        {
            return new Outcome(description, false, null);
        }

        // A rule that only consists of declarations disappears with the last one, and its object
        // keeps the last state.
        if (rule.Parent is null)
        {
            return new Outcome(description, true, null);
        }

        var after = FindValues(style);
        if (style.FindValue(name) is { } value)
        {
            return new Outcome(description, true, $"The value is still \"{value}\".");
        }

        foreach (var (property, text) in after)
        {
            if (!before.TryGetValue(property, out var oldText) || oldText != text)
            {
                return new Outcome(description, true, $"The value of {property} is \"{text}\" instead of \"{oldText}\".");
            }
        }

        var removed = CountParts(name);
        var problem = before.Count - after.Count > removed
            ? $"{before.Count - after.Count} properties are missing instead of {removed}."
            : null;
        return new Outcome(description, true, problem);
    }

    private static int CountParts(string name)
    {
        for (var property = CssProperties.FirstShorthand; (int)property < CssProperties.Count; property++)
        {
            if (CssProperties.GetName(property) == name)
            {
                return CssProperties.GetLonghands(property).Length;
            }
        }

        return name == "all"
            ? CssProperties.Count
            : 1;
    }

    // The values of all properties that have one, with their importance
    private static Dictionary<string, string> FindValues(DeclarationBlock style)
    {
        var values = new Dictionary<string, string>();
        for (var property = CssProperties.FirstLonghand; property < CssProperties.FirstShorthand; property++)
        {
            var name = CssProperties.GetName(property);
            if (style.FindValue(name) is { } value)
            {
                values.Add(name, $"{value} {style.IsImportant(name)}");
            }
        }

        return values;
    }

    // The texts are those of all rules that have to stay as they were.
    private static string? FindOtherChange(StyleSheet sheet, Dictionary<StyleSheetRule, string> texts)
    {
        foreach (var rule in FindAll(sheet))
        {
            // A semicolon can be necessary between the last rule and a new one.
            if (texts.TryGetValue(rule, out var oldText) && rule.ToString().TrimEnd(';') != oldText.TrimEnd(';') && !IsJoined(rule))
            {
                return $"The text of another rule was \"{oldText}\" and is \"{rule}\".";
            }
        }

        return null;
    }

    // Declarations can become longer after the removal of the rule behind them.
    private static bool IsJoined(StyleSheetRule rule)
    {
        return rule.Kind is StyleSheetRuleKind.NestedDeclarations or StyleSheetRuleKind.FunctionDeclarations;
    }

    private string? CompareWithCopy(StyleSheet sheet)
    {
        var actual = Describe(sheet);
        var expected = Describe(_parser.Parse(sheet.ToString()));
        return actual == expected
            ? null
            : $"The rules are\n{actual}\ninstead of\n{expected}";
    }

    private static string Describe(StyleSheet sheet)
    {
        var output = new StringBuilder();
        foreach (var rule in FindAll(sheet))
        {
            output.AppendLine($"{rule.Kind} {rule.Rules.Length} | {rule.Prelude} | {rule.Style}");
        }

        return output.ToString();
    }

    private static List<StyleSheetRule> FindAll(StyleSheet sheet)
    {
        var rules = new List<StyleSheetRule>();
        AddAll(sheet);
        return rules;

        void AddAll(RuleContainer container)
        {
            foreach (var rule in container.Rules)
            {
                rules.Add(rule);
                AddAll(rule);
            }
        }
    }

    private string ChooseText(ImmutableArray<string> texts)
    {
        if (_random.Next(RandomTextRatio) != 0)
        {
            return texts[_random.Next(texts.Length)];
        }

        var pieces = StylePieces.All;
        var count = _random.Next(1, MaximumPieceCount + 1);
        return string.Concat(Enumerable.Range(0, count).Select(_ => pieces[_random.Next(pieces.Length)]));
    }

    private KeyValuePair<string, string> ChooseDeclaration()
    {
        var fields = Declarations[_random.Next(Declarations.Length)].Split('|');
        var value = _random.Next(RandomTextRatio) == 0
            ? ChooseText(Preludes)
            : fields[1];
        return new KeyValuePair<string, string>(fields[0], value);
    }

    // What a change did
    private sealed class Outcome
    {
        public string Description { get; }

        public bool IsChanged { get; }

        public string? Problem { get; }

        public Outcome(string description, bool isChanged, string? problem)
        {
            Description = description;
            IsChanged = isChanged;
            Problem = problem;
        }
    }
}
