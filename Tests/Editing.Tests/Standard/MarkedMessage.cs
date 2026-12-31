using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using Text = HyperText.Dom.Text;

namespace HyperText.Editing.Tests.Standard;

// A message of the standard tests. The marks "[" and "]" are the ends of the selection in a text,
// "{" and "}" those beside a text, and the attributes "data-start" and "data-end" contain the index
// of a child.
internal sealed class MarkedMessage : IDisposable
{
    private const string StartAttribute = "data-start";
    private const string EndAttribute = "data-end";

    private readonly StyleEngine _styles;
    private DomPosition? _start;
    private DomPosition? _end;

    public Element Body { get; }

    public DocumentEditor Editor { get; }

    // The expected results of some tests do not contain the place of the selection.
    public bool HasSelection => _start is not null && _end is not null;

    public MarkedMessage(string markup)
    {
        var document = Parse("");
        Body = document.Body!;
        Body.InnerHtml = markup;
        _start = RemoveMarkAttribute(StartAttribute);
        _end = RemoveMarkAttribute(EndAttribute);
        RemoveMarks();
        var start = _start ?? new DomPosition(Body, 0);
        var end = _end ?? start;
        document.Selection.SetBaseAndExtent(start.Node, start.Offset, end.Node, end.Offset);
        _styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        Editor = new DocumentEditor(_styles, Body);
    }

    public void Dispose()
    {
        Editor.Dispose();
        _styles.Dispose();
    }

    // Compares everything that the user sees. The markup can be different.
    public MessageDifference Compare(MarkedMessage expected, out string report)
    {
        report = "";
        var characters = new CharacterSnapshot(Editor.Session);
        var expectedCharacters = new CharacterSnapshot(expected.Editor.Session);
        if (characters.AllText != expectedCharacters.AllText)
        {
            report = $"The text is {characters.AllText} and not {expectedCharacters.AllText}.";
            return MessageDifference.Text;
        }

        var paragraphs = DescribeParagraphs();
        var expectedParagraphs = expected.DescribeParagraphs();
        if (paragraphs != expectedParagraphs)
        {
            report = $"The paragraphs are {paragraphs} and not {expectedParagraphs}.";
            return MessageDifference.Paragraphs;
        }

        var blocks = DescribeBlocks();
        var expectedBlocks = expected.DescribeBlocks();
        if (blocks != expectedBlocks)
        {
            report = $"The blocks are {blocks} and not {expectedBlocks}.";
            return MessageDifference.Blocks;
        }

        if (characters.FindDifference(expectedCharacters, null, []) is { } difference)
        {
            report = difference;
            return MessageDifference.Formats;
        }

        const string Mark = "|";
        var selection = characters.Replace(Mark);
        var expectedSelection = expectedCharacters.Replace(Mark);
        if (expected.HasSelection && selection != expectedSelection)
        {
            report = $"The selection is {selection} and not {expectedSelection}.";
            return MessageDifference.Selection;
        }

        return MessageDifference.None;
    }

    // The message has to survive being turned into markup and parsed again. The result is null if
    // everything is right.
    public string? FindProblem()
    {
        var markup = Body.InnerHtml;
        var parsedMarkup = Parse(markup).Body!.InnerHtml;
        if (parsedMarkup != markup)
        {
            return $"The parser changes the result to {parsedMarkup}.";
        }

        return FindTexts().Exists(static text => text.Length == 0)
            ? "There is an empty text."
            : null;
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html><body>" + markup, CancellationToken.None).Document;
    }

    // The texts of all paragraphs. Spaces do not matter.
    private string DescribeParagraphs()
    {
        var result = new StringBuilder();
        var paragraphs = Editor.Session.Paragraphs;
        for (var paragraph = paragraphs.FindFirst(); paragraph is not null; paragraph = paragraphs.FindNext(paragraph))
        {
            foreach (var character in paragraph.GetText())
            {
                if (!char.IsWhiteSpace(character))
                {
                    result.Append(character);
                }
            }

            result.Append('/');
        }

        return result.ToString();
    }

    // The kinds of the blocks around each paragraph, its indentation and its alignment
    private string DescribeBlocks()
    {
        const string Indentation = "margin-left: 40px";
        var result = new StringBuilder();
        var paragraphs = Editor.Session.Paragraphs;
        for (var paragraph = paragraphs.FindFirst(); paragraph is not null; paragraph = paragraphs.FindNext(paragraph))
        {
            var level = 0;
            for (var element = paragraph.Block; element != Body; element = element.ParentElement!)
            {
                if (element is HeadingElement or PreformattedElement or TableCellElement or OrderedListElement or UnorderedListElement)
                {
                    result.Append(element.Name.LocalName).Append(' ');
                }

                // The standard uses quotes for the indentation, and we use margins.
                var hasIndentation = element.GetAttribute(HtmlAttribute.Style)?.Contains(Indentation, StringComparison.Ordinal) is true;
                level += element is QuoteElement || hasIndentation
                    ? 1
                    : 0;
            }

            var alignment = _styles.GetStyle(paragraph.Block).Style.Text.TextAlign.ToString();
            result.Append(level).Append(' ').Append(alignment.Replace("Webkit", "").Replace("Start", "Left")).Append('/');
        }

        return result.ToString();
    }

    private List<Text> FindTexts()
    {
        var texts = new List<Text>();
        foreach (var node in Body.Descendants)
        {
            if (node is Text text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }

    private DomPosition? RemoveMarkAttribute(string name)
    {
        if (Body.QuerySelector($"[{name}]") is not { } element)
        {
            return null;
        }

        var index = int.Parse(element.GetAttribute(name)!, CultureInfo.InvariantCulture);
        element.RemoveAttribute(name);
        return new DomPosition(element, index);
    }

    private void RemoveMarks()
    {
        foreach (var text in FindTexts())
        {
            var data = text.Data.ToString();
            var plainText = data.Replace("[", "").Replace("]", "").Replace("{", "").Replace("}", "");
            if (plainText.Length == data.Length)
            {
                continue;
            }

            var parent = text.Parent!;
            var index = text.GetIndex();
            text.Data = plainText;
            _start = FindPosition('[') ?? FindOuterPosition('{') ?? _start;
            _end = FindPosition(']') ?? FindOuterPosition('}') ?? _end;
            if (plainText.Length == 0)
            {
                text.Remove();
            }

            DomPosition? FindPosition(char mark)
            {
                return FindOffset(data, mark) is { } offset
                    ? new DomPosition(text, offset)
                    : null;
            }

            // Such a mark is beside the text. In the middle, it was between two nodes with text.
            DomPosition? FindOuterPosition(char mark)
            {
                if (FindOffset(data, mark) is not { } offset)
                {
                    return null;
                }

                if (offset == 0)
                {
                    return new DomPosition(parent, index);
                }

                return offset < plainText.Length
                    ? new DomPosition(text, offset)
                    : new DomPosition(parent, index + 1);
            }
        }
    }

    // The number of characters before a mark, apart from other marks
    private static int? FindOffset(string data, char mark)
    {
        var end = data.IndexOf(mark);
        if (end < 0)
        {
            return null;
        }

        var offset = 0;
        foreach (var character in data.AsSpan(0, end))
        {
            offset += character is '[' or ']' or '{' or '}'
                ? 0
                : 1;
        }

        return offset;
    }
}
