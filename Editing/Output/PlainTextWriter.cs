using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Paragraphs;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Editing.Output;

// Turns a message into plain text, in the way that people write such mails: with signs before
// quoted lines, numbers before the items of lists, and URIs behind links.
internal sealed class PlainTextWriter
{
    private const char LineBreak = '\n';
    private const string QuoteMark = ">";

    private readonly EditSession _session;
    private readonly bool _includesQuotes;
    private readonly ListEditor _lists;
    private readonly MarkerTexts _markers;
    private readonly StringBuilder _output = new();

    private readonly DomPosition _caret;
    private readonly Paragraph? _caretParagraph;

    // Whether the last line does not contain anything but signs for quotes
    private bool _isAfterEmptyLine = true;

    private int _lineCount;

    // The number of the line that starts the paragraph with the caret
    public int CaretLine { get; private set; }

    // The number of characters between the caret and the end of its paragraph. A list can add
    // characters at the start, so this is the safer way to find the place again.
    public int LengthAfterCaret { get; private set; }

    public PlainTextWriter(EditSession session, bool includesQuotes = true)
    {
        _session = session;
        _includesQuotes = includesQuotes;
        _lists = new ListEditor(session);
        _markers = new MarkerTexts(session.Tree);
        _caret = session.Start;
        _caretParagraph = session.Paragraphs.FindVisible(_caret);
    }

    // The whole message. A line that all mail programs know separates the signature.
    public string Write()
    {
        const string Separator = "-- ";
        var output = new StringBuilder();
        foreach (var part in WriteParts())
        {
            var isSignature = part.Element is { } element && element.ClassList.Contains(DocumentParts.SignatureClass);
            var firstLine = part.Text.AsSpan(0, part.Text.IndexOf(LineBreak));
            if (isSignature && !firstLine.TrimEnd().SequenceEqual(Separator.AsSpan().TrimEnd()))
            {
                output.Append(Separator).Append(LineBreak);
            }

            output.Append(part.Text);
        }

        var text = output.ToString().TrimEnd(LineBreak);
        return text.Length == 0
            ? ""
            : text + LineBreak;
    }

    // The parts in the order of the message
    public List<PlainTextPart> WriteParts()
    {
        var parts = new List<PlainTextPart>();
        Element? element = null;
        Paragraph? previous = null;
        var paragraph = SkipQuotes(_session.Paragraphs.FindFirst());
        while (paragraph is not null)
        {
            if (previous is not null && !_isAfterEmptyLine && HasDistance(previous, paragraph))
            {
                AddLine(CreateQuoteMarks(int.Min(CountQuotes(previous.Block), CountQuotes(paragraph.Block))), "");
            }

            var nextElement = DocumentParts.FindPart(paragraph.Block, _session.Root);
            if (previous is not null && nextElement != element)
            {
                parts.Add(new PlainTextPart(element, _output.ToString()));
                _output.Clear();
            }

            element = nextElement;
            previous = FindRow(paragraph) is { } row
                ? AddRow(paragraph, row)
                : AddParagraph(paragraph);
            paragraph = SkipQuotes(_session.Paragraphs.FindNext(previous));
        }

        if (previous is not null)
        {
            parts.Add(new PlainTextPart(element, _output.ToString()));
        }

        return parts;
    }

    // The paragraph, or the first one after it that belongs to the text
    private Paragraph? SkipQuotes(Paragraph? paragraph)
    {
        while (!_includesQuotes && paragraph is not null && DocumentParts.IsInQuote(paragraph.Block, _session.Root))
        {
            paragraph = _session.Paragraphs.FindNext(paragraph);
        }

        return paragraph;
    }

    private void CheckCaret(Paragraph paragraph)
    {
        if (_caretParagraph is not null && paragraph.IsSame(_caretParagraph))
        {
            var text = new VisibleText(_session.Tree, paragraph);
            CaretLine = _lineCount;
            LengthAfterCaret = text.Characters.Length - text.FindIndex(_caret);
        }
    }

    private Paragraph AddParagraph(Paragraph paragraph)
    {
        CheckCaret(paragraph);
        AddText(paragraph, ParagraphText.Create(_session.Tree, paragraph));
        return paragraph;
    }

    // Cells with a single line each are beside each other. The result is the last paragraph of the
    // row.
    private Paragraph AddRow(Paragraph first, TableRowElement row)
    {
        const char Separator = '\t';
        var line = new StringBuilder();
        var last = first;
        for (var paragraph = first; paragraph is not null && row.Contains(paragraph.Block); paragraph = _session.Paragraphs.FindNext(paragraph))
        {
            if (paragraph != first)
            {
                line.Append(Separator);
            }

            CheckCaret(paragraph);
            line.Append(ParagraphText.Create(_session.Tree, paragraph));
            last = paragraph;
        }

        AddText(first, line.ToString());
        return last;
    }

    // The row of a table that starts with the paragraph, or null. None of its cells contains more
    // than one paragraph.
    private TableRowElement? FindRow(Paragraph paragraph)
    {
        if (_session.Tree.FindFrame(paragraph.Block) is not TableCellElement { Parent: TableRowElement row }
            || (_session.Paragraphs.FindPrevious(paragraph) is { } previous && row.Contains(previous.Block)))
        {
            return null;
        }

        var cells = new HashSet<Element>();
        for (var current = paragraph; current is not null && row.Contains(current.Block); current = _session.Paragraphs.FindNext(current))
        {
            var cell = _session.Tree.FindFrame(current.Block);
            if (cell.Parent != row || !cells.Add(cell))
            {
                return null;
            }
        }

        return cells.Count > 1
            ? row
            : null;
    }

    private void AddText(Paragraph paragraph, string text)
    {
        const char NoBreakSpace = '\u00A0';
        const string SoftHyphen = "\u00AD";
        var quoteMarks = CreateQuoteMarks(CountQuotes(paragraph.Block));
        var markers = _markers.CreateText(FindItems(paragraph), out var indentation);
        var content = text.Replace(NoBreakSpace, ' ').Replace(SoftHyphen, "");
        foreach (var line in content.Split(LineBreak))
        {
            AddLine(quoteMarks, markers + line.TrimEnd());

            // The other lines are below the text of the first one.
            markers = indentation;
        }
    }

    private void AddLine(string quoteMarks, string text)
    {
        var separator = quoteMarks.Length > 0 && !string.IsNullOrWhiteSpace(text)
            ? " "
            : "";
        _output.Append(quoteMarks).Append(separator).Append(text.TrimEnd()).Append(LineBreak);
        _isAfterEmptyLine = string.IsNullOrWhiteSpace(text);
        _lineCount++;
    }

    private static string CreateQuoteMarks(int count)
    {
        return new StringBuilder().Insert(0, QuoteMark, count).ToString();
    }

    private int CountQuotes(Element block)
    {
        var count = 0;
        for (var element = block; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (DocumentParts.IsQuote(element))
            {
                count++;
            }
        }

        return count;
    }

    // The items around a paragraph with the outermost one first. Each of them contains whether its
    // marker is beside the paragraph.
    private List<ListMarker> FindItems(Paragraph paragraph)
    {
        var items = new List<ListMarker>();
        for (var element = paragraph.Block; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (element is ListItemElement item && ListEditor.IsList(item.Parent))
            {
                items.Add(new ListMarker(item, _lists.IsFirstInItem(paragraph, item)));
            }
        }

        items.Reverse();
        return items;
    }

    // Whether the margins between two paragraphs are about as high as a line.
    private bool HasDistance(Paragraph previous, Paragraph next)
    {
        const double LinePart = 0.5;
        if (previous.Block == next.Block)
        {
            return false;
        }

        var distance = double.Max(
            FindMargin(previous.Block, next.Block, static style => style.Edge.MarginBottom),
            FindMargin(next.Block, previous.Block, static style => style.Edge.MarginTop));
        return distance >= _session.Tree.GetStyle(next.Block).Font.FontSize * LinePart;
    }

    // The largest margin of the blocks around the first paragraph that end before the other one
    private double FindMargin(Element block, Element other, Func<ComputedStyle, StyleLength> findLength)
    {
        var margin = 0.0;
        for (var element = block; element is not null && element != _session.Root && !element.Contains(other); element = element.ParentElement)
        {
            if (findLength(_session.Tree.GetStyle(element)) is { Kind: StyleLengthKind.Pixels, Number: var number })
            {
                margin = double.Max(margin, number);
            }
        }

        return margin;
    }
}
