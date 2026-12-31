using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Output;

// Creates a copy of a message that only consists of plain lines, and of quotes around lines with
// signs for them. It contains exactly what the reader of a plain text gets. The signature and the
// original remain parts of their own.
internal sealed class PlainTextConverter
{
    private const char QuoteSign = '>';
    private const char Space = ' ';
    private const char LineBreak = '\n';

    private readonly Document _document;
    private readonly EditOptions _options;
    private readonly PlainTextWriter _writer;
    private int _lineCount;

    // The copy belongs to the document of the message, but is not in its tree.
    public DocumentFragment Content { get; }

    // The place in the copy where the caret is in the message
    public DomPosition Caret { get; private set; }

    public PlainTextConverter(EditSession session)
    {
        _document = session.Document;
        _options = session.Options;
        _writer = new PlainTextWriter(session);
        Content = _document.CreateFragment();
        Caret = new DomPosition(Content, 0);
        foreach (var part in _writer.WriteParts())
        {
            AddPart(part);
        }
    }

    private void AddPart(PlainTextPart part)
    {
        ContainerNode container = Content;
        if (part.Element is { } element)
        {
            var partClass = element.ClassList.Contains(DocumentParts.SignatureClass)
                ? DocumentParts.SignatureClass
                : DocumentParts.QuoteClass;
            var copy = _document.CreateElement(HtmlTag.Div);
            copy.SetAttribute(HtmlAttribute.Class, partClass);
            container = Content.AppendChild(copy);
        }

        AddLines(container.AppendChild(CreateBlock()), part.Text);
    }

    // The style keeps all spaces and tabs.
    private Element CreateBlock()
    {
        var block = _document.CreateElement(HtmlTag.Div);
        foreach (var (format, value) in _options.DefaultFormats)
        {
            StyleText.Set(block, format.PropertyName, value);
        }

        StyleText.Set(block, "white-space", "pre-wrap");
        return block;
    }

    private void AddLines(Element block, string text)
    {
        // The block, and the quotes around the current line
        var containers = new List<Element> { block };
        var lines = text.AsSpan();
        if (lines.EndsWith(LineBreak))
        {
            // It belongs to the last line.
            lines = lines[..^1];
        }

        foreach (var range in lines.Split(LineBreak))
        {
            var content = RemoveQuoteSigns(lines[range], out var level);
            while (containers.Count > level + 1)
            {
                containers.RemoveAt(containers.Count - 1);
            }

            while (containers.Count <= level)
            {
                containers.Add(containers[^1].AppendChild(QuoteEditor.CreateCiteQuote(_document)));
            }

            AddLine(containers[^1], content);
        }
    }

    // People put spaces between the signs or leave them out. The first space after the signs
    // separates them from the text.
    private ReadOnlySpan<char> RemoveQuoteSigns(ReadOnlySpan<char> line, out int level)
    {
        level = 0;
        var rest = line;
        while (level < _options.MaximumQuoteLevel && rest.StartsWith(QuoteSign))
        {
            level++;
            rest = rest[1..];
            if (rest.StartsWith(Space))
            {
                rest = rest[1..];
            }
        }

        return rest;
    }

    private void AddLine(Element container, ReadOnlySpan<char> text)
    {
        var line = container.AppendChild(_document.CreateElement(HtmlTag.Div));
        if (text.IsWhiteSpace())
        {
            line.AppendChild(_document.CreateElement(HtmlTag.Br));
        }
        else
        {
            line.AppendChild(_document.CreateText(text.ToString()));
        }

        if (_lineCount == _writer.CaretLine)
        {
            Caret = line.FirstChild is Text { Length: var length } node
                ? new DomPosition(node, int.Max(0, length - _writer.LengthAfterCaret))
                : new DomPosition(line, 0);
        }

        _lineCount++;
    }
}
