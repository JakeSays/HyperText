using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Paragraphs;

// Moves paragraphs into quotes and out of them, and splits quotes for comments. A quote is a
// "blockquote" element.
internal sealed class QuoteEditor
{
    // Mail programs recognize this attribute, and the border shows the quote in all others.
    private const string QuoteType = "cite";
    private const string QuoteStyle = "margin: 0 0 0 8px; border-left: 1px solid #cccccc; padding-left: 8px";

    private readonly EditSession _session;
    private readonly BlockEditor _blocks;

    public QuoteEditor(EditSession session)
    {
        _session = session;
        _blocks = new BlockEditor(session);
    }

    // The innermost quote around a paragraph, or null. The cell of a table inside of the quote
    // cannot be split, so its content does not count.
    public Element? FindQuote(Paragraph paragraph)
    {
        for (var element = paragraph.Block; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (DocumentParts.IsQuote(element))
            {
                return element;
            }

            if (_session.Tree.IsFrame(element))
            {
                return null;
            }
        }

        return null;
    }

    public static Element CreateCiteQuote(Document document)
    {
        var quote = document.CreateElement(HtmlTag.Blockquote);
        quote.SetAttribute(HtmlAttribute.Type, QuoteType);
        quote.SetAttribute(HtmlAttribute.Style, QuoteStyle);
        return quote;
    }

    // Divides all quotes around the caret, and puts an empty line between the parts.
    public void Split(Paragraph paragraph, int index)
    {
        var quote = FindQuote(paragraph)!;
        while (quote.ParentElement is { } container && FindQuoteAround(container) is { } outer)
        {
            quote = outer;
        }

        Node first;
        Node last;
        if (paragraph.IsEmpty && StructureEditor.IsolateParagraph(paragraph) is { Count: > 0 } nodes)
        {
            first = nodes[0];
            last = nodes[^1];
        }
        else
        {
            first = _session.Document.CreateElement(HtmlTag.Br);
            last = first;
            TextInserter.InsertNode(first, paragraph.FindPosition(index));
            if (index == paragraph.Length && paragraph.Break is { Parent: { } parent } lineBreak)
            {
                // The line now ends at the edge of the quote.
                lineBreak.Remove();
                _session.Structure.RemoveEmptyInlines(parent);
            }
        }

        var separated = _blocks.Isolate(first, last, quote.Parent!);
        var line = _session.CreateLine();
        separated.Parent!.InsertBefore(line, separated);
        separated.Remove();
        _session.ApplyDefaultFormat(line);
        _session.SetCaret(new DomPosition(line, 0));
    }

    // Moves a paragraph out of the innermost quote.
    public void Lift(Paragraph paragraph)
    {
        var quote = FindQuote(paragraph)!;
        var block = _blocks.Separate(paragraph);
        _blocks.Isolate(block, block, quote.Parent!);
        StructureEditor.Unwrap(quote);
    }

    // Puts a quote around paragraphs.
    public void Wrap(List<Paragraph> paragraphs)
    {
        var blocks = new List<Element>();
        foreach (var paragraph in paragraphs)
        {
            blocks.Add(_blocks.Separate(_blocks.Refresh(paragraph)));
        }

        var ancestor = blocks[0].Parent!;
        while (!ancestor.Contains(blocks[^1]) || ListEditor.IsList(ancestor) || ancestor is TableElement or TableSectionElement or TableRowElement)
        {
            ancestor = ancestor.Parent!;
        }

        var first = FindChild(ancestor, blocks[0]);
        var last = FindChild(ancestor, blocks[^1]);
        var nodes = new List<Node>();
        for (var node = first; node is not null; node = node.NextSibling)
        {
            nodes.Add(node);
            if (node == last)
            {
                break;
            }
        }

        var quote = CreateQuote();
        StructureEditor.Wrap(quote, nodes);
        _blocks.MakeRoom(quote);
    }

    private Element CreateQuote()
    {
        // The margins of a plain element would become empty lines in a plain text.
        var isCited = _session.Options.UseCiteQuotes || !_session.Options.AllowFormatting;
        return isCited
            ? CreateCiteQuote(_session.Document)
            : _session.Document.CreateElement(HtmlTag.Blockquote);
    }

    private Element? FindQuoteAround(Element start)
    {
        for (var element = start; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (DocumentParts.IsQuote(element))
            {
                return element;
            }

            if (_session.Tree.IsFrame(element))
            {
                return null;
            }
        }

        return null;
    }

    private static Node FindChild(ContainerNode ancestor, Node node)
    {
        var child = node;
        while (child.Parent != ancestor)
        {
            child = child.Parent!;
        }

        return child;
    }
}
