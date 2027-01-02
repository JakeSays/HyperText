using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Layout.Styles;

namespace HyperText.Editing.Paragraphs;

// Turns the selected paragraphs into headings, normal text or preformatted text.
internal sealed class ParagraphStyleCommand : ContentCommand
{
    private const char Space = ' ';
    private const char NoBreakSpace = '\u00A0';
    private const char LineBreak = '\n';

    private readonly ParagraphStyle _style;

    public ParagraphStyleCommand(ParagraphStyle style)
    {
        _style = style;
    }

    // The kind of a paragraph with this block around it
    public static ParagraphStyle Find(EditSession session, Element block)
    {
        for (var element = block; element is not null && element != session.Root; element = element.ParentElement)
        {
            switch (element.Tag)
            {
                case HtmlTag.H1:
                    return ParagraphStyle.Heading1;
                case HtmlTag.H2:
                    return ParagraphStyle.Heading2;
                case HtmlTag.H3:
                    return ParagraphStyle.Heading3;
                case HtmlTag.H4:
                    return ParagraphStyle.Heading4;
                case HtmlTag.H5:
                    return ParagraphStyle.Heading5;
                case HtmlTag.H6:
                    return ParagraphStyle.Heading6;
                case HtmlTag.Pre:
                    return ParagraphStyle.Preformatted;
                default:
                    break;
            }

            if (session.Tree.IsFrame(element))
            {
                break;
            }
        }

        return ParagraphStyle.Normal;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        return 1;
    }

    protected override void Change(EditSession session)
    {
        var blocks = new BlockEditor(session);
        var changed = new List<Element>();
        SplitLines(session, blocks);
        blocks.ChangeSelected(paragraph =>
        {
            if (Find(session, paragraph.Block) != _style)
            {
                session.Spaces.RemoveInvisibleSpaces(paragraph);
                changed.Add(ChangeBlock(session, blocks.Separate(blocks.Refresh(paragraph))));
            }
        });

        if (_style is not ParagraphStyle.Preformatted)
        {
            return;
        }

        // Several lines belong into the same element.
        var keeper = new SelectionKeeper(session);
        foreach (var block in changed)
        {
            JoinWithPrevious(session, block);
        }

        keeper.Restore();
    }

    private Element ChangeBlock(EditSession session, Element block)
    {
        var tag = FindTag(session.Options);
        var isHeading = _style is not (ParagraphStyle.Normal or ParagraphStyle.Preformatted);
        Element result;
        if (block is HeadingElement or PreformattedElement && _style is ParagraphStyle.Normal && block.Parent is ListItemElement item && item.FirstChild == item.LastChild)
        {
            StructureEditor.Unwrap(block);
            result = item;
        }
        else if (block is DivElement or ParagraphElement or HeadingElement or PreformattedElement || block.Tag is HtmlTag.Address)
        {
            result = BlockEditor.Rename(block, tag);
        }
        else
        {
            // For example, the item of a list stays around its heading.
            result = session.Document.CreateElement(tag);
            var children = new List<Node>();
            foreach (var child in block.Children)
            {
                children.Add(child);
            }

            StructureEditor.Wrap(result, children);
        }

        new BlockEditor(session).MakeRoom(result);
        if (isHeading)
        {
            // The size of normal text would hide the difference.
            StyleText.Set(result, "font-size", null);
            StyleText.Set(result, "font-weight", null);
        }

        ExchangeSpaces(session, result);
        session.ProtectLater(result);
        return result;
    }

    private HtmlTag FindTag(EditOptions options)
    {
        return _style switch
        {
            ParagraphStyle.Normal => options.LineTag,
            ParagraphStyle.Heading1 => HtmlTag.H1,
            ParagraphStyle.Heading2 => HtmlTag.H2,
            ParagraphStyle.Heading3 => HtmlTag.H3,
            ParagraphStyle.Heading4 => HtmlTag.H4,
            ParagraphStyle.Heading5 => HtmlTag.H5,
            ParagraphStyle.Heading6 => HtmlTag.H6,
            ParagraphStyle.Preformatted => HtmlTag.Pre,
            _ => throw new InvalidOperationException("The style is not defined."),
        };
    }

    // The line breaks inside the text only work in preformatted text, so they become elements
    // before the change.
    private void SplitLines(EditSession session, BlockEditor blocks)
    {
        if (_style is ParagraphStyle.Preformatted)
        {
            return;
        }

        var texts = new List<Text>();
        foreach (var paragraph in blocks.PrepareSelected())
        {
            foreach (var leaf in paragraph.Leaves)
            {
                if (leaf is Text text && text.Data.Contains(LineBreak) && session.Tree.GetStyle(text).PreservesBreaks)
                {
                    texts.Add(text);
                }
            }
        }

        if (texts.Count == 0)
        {
            return;
        }

        using var range = session.Document.CreateRange();
        range.SetEnd(session.End.Node, session.End.Offset);
        range.SetStart(session.Start.Node, session.Start.Offset);
        foreach (var text in texts)
        {
            var current = text;
            while (current.Data.IndexOf(LineBreak) is >= 0 and var index)
            {
                current = BlockEditor.ReplaceLineBreak(current, index);
            }
        }

        session.Select(range.Start, range.End);
    }

    // Preformatted text does not need spaces that stay visible, and other text does.
    private static void ExchangeSpaces(EditSession session, Element block)
    {
        var paragraph = session.Paragraphs.Find(new DomPosition(block, 0));
        if (block is not PreformattedElement)
        {
            session.Spaces.Balance(paragraph);
            return;
        }

        foreach (var leaf in paragraph.Leaves)
        {
            if (leaf is Text text)
            {
                for (var i = text.Data.IndexOf(NoBreakSpace); i >= 0; i = text.Data.IndexOf(NoBreakSpace, i))
                {
                    SpaceEditor.ReplaceCharacter(text, i, Space);
                }
            }
        }
    }

    private static void JoinWithPrevious(EditSession session, Element block)
    {
        if (block.PreviousElementSibling is not PreformattedElement previous || session.HasVisibleContent(FindNodesBetween(previous, block)))
        {
            return;
        }

        // An empty line at the end already has a line break.
        if (session.Paragraphs.FindVisible(new DomPosition(previous, previous.GetLength())) is { Break: null })
        {
            previous.AppendChild(session.Document.CreateElement(HtmlTag.Br));
        }

        while (block.FirstChild is { } child)
        {
            previous.AppendChild(child);
        }

        block.Remove();
    }

    private static List<Node> FindNodesBetween(Node first, Node last)
    {
        var nodes = new List<Node>();
        for (var node = first.NextSibling; node is not null && node != last; node = node.NextSibling)
        {
            nodes.Add(node);
        }

        return nodes;
    }
}
