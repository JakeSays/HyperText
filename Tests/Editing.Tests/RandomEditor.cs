using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Selection;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;

namespace HyperText.Editing.Tests;

// Runs random commands on a random message, and checks what has to be true after each of them.
internal sealed class RandomEditor
{
    private static readonly string[] Rules =
    [
        "b { color: green }",
        "b, strong { font-weight: normal !important }",
        "i { font-size: 20px !important }",
        "u { text-decoration: none !important; font-style: italic }",
        "span { color: blue !important }",
        "span { font-size: 9px; background-color: lime }",
        "span { font-family: serif !important; font-weight: bold }",
        "a { color: red; text-decoration: none }",
        "sup { vertical-align: baseline; color: green }",
        "p { text-align: right !important }",
    ];

    private readonly Random _random;
    private readonly StringBuilder _report = new();

    // Whether the message follows the rules for lists and headings at the start. Commands do not
    // repair the parts that they do not touch.
    private bool _checksStructure;

    // The current command, for a tool that watches its duration
    public string Report => _report.ToString();

    public RandomEditor(int seed)
    {
        _random = new Random(seed);
    }

    // The result describes the first problem, or is null if everything is right.
    public string? Run(int commandCount)
    {
        return Run(new RandomMarkup(_random).Create(), commandCount);
    }

    // The same with a style sheet, as a quote with its original CSS has it. Its rules work against
    // the commands for characters.
    public string? RunWithRules(int commandCount)
    {
        const int MaximumRuleCount = 3;
        var sheet = new StringBuilder();
        for (var i = _random.Next(MaximumRuleCount); i >= 0; i--)
        {
            sheet.Append(Rules[_random.Next(Rules.Length)]);
        }

        return Run(new RandomMarkup(_random).Create(), commandCount, sheet.ToString());
    }

    // The same with a certain message
    public string? Run(string startMarkup, int commandCount, string styleSheet = "")
    {
        // After the second time, the parser does not change anything anymore.
        var markup = Parse(Parse(startMarkup).InnerHtml).InnerHtml;
        var body = Parse(markup, styleSheet);
        var document = body.Document;
        using var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        using var editor = new DocumentEditor(styles, body);
        _checksStructure = true;
        foreach (var node in body.Descendants)
        {
            _checksStructure &= node is not Element element || FindProblem(element) is null;
        }

        var states = new List<string> { markup };
        for (var i = 0; i < commandCount; i++)
        {
            var command = RandomCommand.All[_random.Next(RandomCommand.All.Length)];
            if (i == 0 || _random.Next(3) == 0)
            {
                SelectAnything(_random, document, body);
                editor.EndTyping();
            }

            _report.Clear();
            _report.Append(command.Label).Append(" on ").Append(styleSheet).Append(body.InnerHtml).Append(", selection ").Append(Describe(document.Selection, body));
            try
            {
                if (Run(editor, command) is { } problem)
                {
                    return _report.Append(" resulted in ").Append(body.InnerHtml).Append(": ").Append(problem).ToString();
                }
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                return _report.Append(" failed: ").Append(exception).ToString();
            }

            if (!editor.History.CanUndo)
            {
                // A signature before the first step belongs to the original state.
                states = [body.InnerHtml];
            }
            else if (body.InnerHtml != states[^1])
            {
                states.Add(body.InnerHtml);
            }
        }

        return CheckHistory(editor, body, states);
    }

    private string? Run(DocumentEditor editor, RandomCommand command)
    {
        var session = editor.Session;
        var before = new CharacterSnapshot(session);
        var expectedState = FormatState.On;
        if (command.IsToggle && new FormatReader(session).FindState(command.Format!, command.Value) is FormatState.On)
        {
            expectedState = FormatState.Off;
        }

        var isCollapsed = session.IsCollapsed;
        var maximumDepth = FindMaximumDepth(session, command.Command);
        editor.Execute(command.Command);
        if (FindProblem(session.Root, session.Document.Selection) is { } problem)
        {
            return problem;
        }

        if (session.Tree.Depth > maximumDepth)
        {
            return $"The depth is {session.Tree.Depth} and not at most {maximumDepth}.";
        }

        if (!isCollapsed && command.Replacement is { } replacement && new CharacterSnapshot(session).AllText != before.Replace(replacement))
        {
            return $"The text is {new CharacterSnapshot(session).AllText} and not {before.Replace(replacement)}.";
        }

        if (command.KeepsText && new CharacterSnapshot(session).FindDifference(before, command.Format, command.IgnoredFormats) is { } difference)
        {
            return difference;
        }

        if (command.MovesText && new CharacterSnapshot(session).FindDifferenceAfterMove(before) is { } otherDifference)
        {
            return otherDifference;
        }

        if (command.Format is { } format && before.HasSelectedText)
        {
            var state = new FormatReader(session).FindState(format, command.Value);
            if (state != expectedState)
            {
                return $"The state is {state} and not {expectedState} because of {FindOtherTexts(session, format)}.";
            }
        }

        return null;
    }

    // The deepest level that the message may have after a command. An empty message gets its first
    // line with any command, and a new paragraph its line break. Writing and deleting are always
    // possible, also with formats that the user has chosen before.
    private static int FindMaximumDepth(EditSession session, EditCommand command)
    {
        const int LineLevelCount = 2;
        return session.Pending.Place is null && command is ContentCommand contentCommand && contentCommand.CountAddedLevels(session) is > 0 and var count
            ? session.Tree.Depth + count + LineLevelCount
            : int.MaxValue;
    }

    // The values of a format in the selection, each with the elements around the first text that
    // has it
    private static string FindOtherTexts(EditSession session, CharacterFormat format)
    {
        var values = new Dictionary<string, string>();
        foreach (var node in session.Root.Descendants)
        {
            if (node is not Text text
                || string.IsNullOrWhiteSpace(text.Data)
                || new DomPosition(text, text.Length).CompareTo(session.Start) <= 0
                || new DomPosition(text, 0).CompareTo(session.End) >= 0)
            {
                continue;
            }

            var names = new List<string>();
            for (var element = text.ParentElement; element is not null && element != session.Root; element = element.ParentElement)
            {
                names.Add($"{element.Name.LocalName} {session.Tree.Classify(element)}");
            }

            values.TryAdd(format.FindValue(session.Tree, text) ?? "nothing", string.Join(" in ", names));
        }

        return string.Join(", ", values.Select(pair => $"{pair.Key} at {pair.Value}"));
    }

    private static Element Parse(string markup, string styleSheet = "")
    {
        var page = $"<!DOCTYPE html><style>{styleSheet}</style><body>{markup}";
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(page, CancellationToken.None).Document.Body!;
    }

    private static string? CheckHistory(DocumentEditor editor, Element body, List<string> states)
    {
        var last = states[^1];
        while (editor.History.CanUndo)
        {
            editor.History.Undo();
            if (!states.Contains(body.InnerHtml))
            {
                return $"Undo resulted in {body.InnerHtml}, which was never there before.";
            }
        }

        if (body.InnerHtml != states[0])
        {
            return $"Undo resulted in {body.InnerHtml} and not in {states[0]}.";
        }

        while (editor.History.CanRedo)
        {
            editor.History.Redo();
        }

        return body.InnerHtml == last
            ? null
            : $"Redo resulted in {body.InnerHtml} and not in {last}.";
    }

    private string? FindProblem(Element body, DomSelection selection)
    {
        var markup = body.InnerHtml;
        var parsedMarkup = Parse(markup).InnerHtml;
        if (parsedMarkup != markup)
        {
            const int ExcerptLength = 400;
            var index = markup.AsSpan().CommonPrefixLength(parsedMarkup);
            var start = Math.Max(0, index - ExcerptLength);
            var excerpt = markup[start..Math.Min(markup.Length, index + ExcerptLength)];
            var parsedExcerpt = parsedMarkup[start..Math.Min(parsedMarkup.Length, index + ExcerptLength)];
            return $"The parser changes {excerpt} to {parsedExcerpt}.";
        }

        if (selection.Anchor is not { } anchor || selection.Focus is not { } focus || !body.Contains(anchor.Node) || !body.Contains(focus.Node))
        {
            return "The selection is outside of the message.";
        }

        foreach (var node in body.Descendants)
        {
            if (node is Text { Length: 0 })
            {
                return "There is an empty text.";
            }

            if (_checksStructure && node is Element element && FindProblem(element) is { } problem)
            {
                return problem;
            }
        }

        return null;
    }

    private static string? FindProblem(Element element)
    {
        if (ListEditor.IsList(element))
        {
            if (element.FirstElementChild is null)
            {
                return "There is an empty list.";
            }

            foreach (var child in element.Children)
            {
                if (child is Element and not ListItemElement && !ListEditor.IsList(child))
                {
                    return $"A list contains {((Element)child).OuterHtml}.";
                }
            }
        }

        var isInHeading = element is DivElement or ParagraphElement or HeadingElement or PreformattedElement or QuoteElement
            && element.ParentElement is HeadingElement or ParagraphElement or PreformattedElement;
        return isInHeading
            ? $"{element.ParentElement!.Tag} contains a block."
            : null;
    }

    public static void SelectAnything(Random random, Document document, Element body)
    {
        var positions = new List<DomPosition>();
        for (var i = 0; i <= body.GetLength(); i++)
        {
            positions.Add(new DomPosition(body, i));
        }

        foreach (var node in body.Descendants)
        {
            // A caret is never inside of these.
            if (node is ImageElement or HorizontalRuleElement or LineBreakElement)
            {
                continue;
            }

            var length = node.GetLength();
            for (var i = 0; i <= length; i++)
            {
                positions.Add(new DomPosition(node, i));
            }
        }

        var anchor = positions[random.Next(positions.Count)];
        var focus = random.Next(2) == 0
            ? anchor
            : positions[random.Next(positions.Count)];
        document.Selection.SetBaseAndExtent(anchor.Node, anchor.Offset, focus.Node, focus.Offset);
    }

    private static string Describe(DomSelection selection, Element body)
    {
        return $"{Describe(selection.Anchor!.Value, body)} to {Describe(selection.Focus!.Value, body)}";
    }

    // The way to a position, starting at the body
    private static string Describe(DomPosition position, Element body)
    {
        var path = position.Offset.ToString(CultureInfo.InvariantCulture);
        for (var node = position.Node; node != body; node = node.Parent!)
        {
            path = $"{node.GetIndex()}/{path}";
        }

        return path;
    }
}
