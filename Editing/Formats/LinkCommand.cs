using System.Collections.Generic;
using System.Text;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Paragraphs;
using Text = HyperText.Dom.Text;

namespace HyperText.Editing.Formats;

// Turns the selected text into a link, changes the link with the caret, or removes links.
internal sealed class LinkCommand : ContentCommand
{
    // The new address, or null to remove the links
    private readonly string? _address;

    // The new text, or null to keep the old one
    private readonly string? _text;

    public LinkCommand(string? address, string? text)
    {
        _address = address;
        _text = string.IsNullOrEmpty(text)
            ? null
            : text;
    }

    internal override int CountAddedLevels(EditSession session)
    {
        // A new text has the font, the size and the weight of the old one, and each of them can need an element.
        const int LevelsForText = 4;
        const int LevelsForAddress = 1;
        if (_address is null)
        {
            return 0;
        }

        return _text is null
            ? LevelsForAddress
            : LevelsForText;
    }

    protected override bool CanChange(EditSession session)
    {
        return _address is not null
            || FindLinkAtCaret(session) is not null
            || new FormatReader(session).FindState(LinkFormat.Instance) is not FormatState.Off;
    }

    protected override void Change(EditSession session)
    {
        var link = FindLinkAtCaret(session);
        if (_address is null)
        {
            if (link is null)
            {
                new FormatEditor(session).Apply(LinkFormat.Instance, null);
            }
            else
            {
                Remove(session, link);
            }
        }
        else if (link is not null)
        {
            link.SetAttribute(HtmlAttribute.Href, _address);
            if (_text is not null && _text != link.TextContent)
            {
                ReplaceText(session, link, _text);
            }
        }
        else if (session.IsCollapsed || (_text is not null && _text != FindSelectedText(session)))
        {
            Insert(session, _text ?? _address, _address);
        }
        else
        {
            new FormatEditor(session).Apply(LinkFormat.Instance, _address);
        }
    }

    // The link that the user means while nothing is selected, or null
    private static AnchorElement? FindLinkAtCaret(EditSession session)
    {
        return session.IsCollapsed
            ? session.FindLink(session.Start.Node)
            : null;
    }

    // Removes a whole link. Its text and the caret stay.
    private static void Remove(EditSession session, AnchorElement link)
    {
        var keeper = new SelectionKeeper(session);
        var leaves = new List<Node>();
        foreach (var node in link.Descendants)
        {
            if (session.Tree.Classify(node) is ContentKind.Text or ContentKind.Symbol)
            {
                leaves.Add(node);
            }
        }

        if (link.Parent is PreformattedElement parent)
        {
            session.ProtectLater(parent);
        }

        LinkFormat.Instance.RemoveFrom(session.Tree, link);
        if (link.HasAttributes)
        {
            // The other attributes still have an effect.
            BlockEditor.Rename(link, HtmlTag.Span);
        }
        else
        {
            StructureEditor.Unwrap(link);
        }

        var joiner = new NeighborJoiner(session.Tree);
        foreach (var leaf in leaves)
        {
            if (leaf.Parent is not null)
            {
                joiner.Join(leaf);
            }
        }

        keeper.Restore(joiner);
    }

    // The new text has the look of the first letter of the old one.
    private static void ReplaceText(EditSession session, AnchorElement link, string text)
    {
        Text? first = null;
        var others = new List<Node>();
        foreach (var node in link.Descendants)
        {
            if (first is null && node is Text candidate && !string.IsNullOrWhiteSpace(candidate.Data))
            {
                first = candidate;
            }
            else if (node is not ContainerNode { FirstChild: not null })
            {
                others.Add(node);
            }
        }

        foreach (var node in others)
        {
            var parent = node.Parent!;
            node.Remove();
            while (parent != link && parent is { FirstChild: null, Parent: { } outer })
            {
                parent.Remove();
                parent = outer;
            }
        }

        if (first is null)
        {
            first = link.AppendChild(link.Document.CreateText(text));
        }
        else
        {
            first.Data = text;
        }

        Complete(session, new DomPosition(first, text.Length), text.Length);
    }

    // Replaces the selection by a new link. The other formats are those of the text at the same place.
    private static void Insert(EditSession session, string text, string address)
    {
        new ContentRemover(session).RemoveSelection();
        new TextInserter(session).Insert(text);
        var end = session.Start;
        var paragraph = session.Paragraphs.FindVisible(end)!;
        session.Select(paragraph.FindPosition(paragraph.FindIndex(end) - text.Length), end);
        new FormatEditor(session).Apply(LinkFormat.Instance, address);
        session.SetCaret(session.End);
    }

    // Spaces at the ends of the text must stay visible. The caret is behind the text.
    private static void Complete(EditSession session, DomPosition end, int length)
    {
        if (session.Paragraphs.FindVisible(end) is not { } paragraph)
        {
            return;
        }

        var index = paragraph.FindIndex(end);
        session.Spaces.Balance(paragraph, index - length, index);
        session.SetCaret(paragraph.FindPosition(index));
    }

    private static string FindSelectedText(EditSession session)
    {
        var text = new StringBuilder();
        var hasWholeTexts = session.FindCells() is not null;
        var start = session.Start;
        var end = session.End;
        foreach (var leaf in session.FindSelectedLeaves())
        {
            if (leaf is not Text node)
            {
                text.Append(Paragraph.Symbol);
                continue;
            }

            var first = node == start.Node && !hasWholeTexts
                ? start.Offset
                : 0;
            var last = node == end.Node && !hasWholeTexts
                ? end.Offset
                : node.Length;
            text.Append(node.Data, first, last - first);
        }

        return text.ToString();
    }
}
