using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// Creates elements for single paragraphs, so that a command can change one of them alone.
internal sealed class BlockEditor
{
    private readonly EditSession _session;

    public BlockEditor(EditSession session)
    {
        _session = session;
    }

    // The same as the next method, but an empty message gets a paragraph before.
    public List<Paragraph> PrepareSelected()
    {
        _session.EnsureParagraph(_session.Start);
        return FindSelected();
    }

    // The selected paragraphs. The last one does not count if the selection ends at its start.
    public List<Paragraph> FindSelected()
    {
        if (_session.FindCells() is { } range)
        {
            return [.. range.Cells.SelectMany(cell => _session.Paragraphs.FindAllIn(cell.Element))];
        }

        if (_session.Paragraphs.FindVisible(_session.Start) is not { } first)
        {
            return [];
        }

        if (_session.IsCollapsed || _session.Paragraphs.FindVisible(_session.End) is not { } last)
        {
            return [first];
        }

        var paragraphs = _session.Paragraphs.FindAll(first, last);
        if (paragraphs.Count > 1 && last.FindIndex(_session.End) == 0 && !last.IsEmpty)
        {
            paragraphs.RemoveAt(paragraphs.Count - 1);
        }

        return paragraphs;
    }

    // Changes each selected paragraph. The selection stays.
    public void ChangeSelected(Action<Paragraph> change)
    {
        var paragraphs = PrepareSelected();
        var keeper = new SelectionKeeper(_session);
        foreach (var paragraph in paragraphs)
        {
            // The change of one paragraph can move the next one to other elements.
            change(Refresh(paragraph));
        }

        keeper.Restore();
    }

    // Finds a paragraph again after changes around it.
    public Paragraph Refresh(Paragraph paragraph)
    {
        // Texts with invisible spaces can be gone.
        var node = paragraph.Leaves.Find(leaf => _session.Root.Contains(leaf) && !(leaf is Text text && _session.Paragraphs.IsBlank(text)))
            ?? paragraph.Break;
        return node is null
            ? _session.Paragraphs.FindVisible(new DomPosition(paragraph.Block, 0))!
            : _session.Paragraphs.FindVisible(DomPosition.GetBefore(node))!;
    }

    // Finds the block that only contains this paragraph, or creates it.
    public Element Separate(Paragraph paragraph)
    {
        var block = paragraph.Block;
        if (IsAlone(paragraph))
        {
            if (paragraph.Leaves.Count == 0 && paragraph.Break is null)
            {
                // An empty item only has a height because of its bullet, and other blocks need a
                // line break for that.
                block.AppendChild(_session.Document.CreateElement(HtmlTag.Br));
            }

            return block;
        }

        var nodes = StructureEditor.IsolateParagraph(paragraph);
        if (nodes.Count == 0)
        {
            nodes.Add(block.AppendChild(_session.Document.CreateElement(HtmlTag.Br)));
        }

        // These elements cannot contain blocks, so the other lines get copies of the element.
        if (block is ParagraphElement or HeadingElement or PreformattedElement)
        {
            Isolate(nodes[0], nodes[^1], block.Parent!);
            _session.ProtectLater(block);
            _session.RemoveUselessBreak(_session.Paragraphs.Find(new DomPosition(block, 0)));
            return block;
        }

        var wrapper = _session.Document.CreateElement(ListEditor.GetContentTag(block, _session.Options));
        StructureEditor.Wrap(wrapper, nodes);
        CompleteItem(wrapper);
        MakeRoom(wrapper);
        _session.RemoveUselessBreak(_session.Paragraphs.Find(new DomPosition(wrapper, 0)));
        return wrapper;
    }

    // Moves a block out of all elements that cannot contain one. The parser would do the same with
    // the finished message, but in other places. Such elements can be around a block because a
    // style can display any element as a block.
    public void MakeRoom(Element block)
    {
        var ancestor = block.ParentElement;
        while (ancestor is not null && ancestor != _session.Root && !_session.Tree.IsFrame(ancestor))
        {
            var next = ancestor.ParentElement;

            // Some messages use headings as containers. Such a heading decides about the look of
            // its blocks, so it usually stays.
            if (ancestor is ParagraphElement or PreformattedElement || (ancestor is HeadingElement && block is HeadingElement))
            {
                Isolate(block, block, ancestor.Parent!);
                Rename(ancestor, HtmlTag.Div);
            }

            ancestor = next;
        }
    }

    // Some lists show several items in one line. If such a line becomes an item, it must not
    // directly contain others, and it needs a style of its own to be a line. Other blocks stay as
    // they are.
    public void CompleteItem(Element block)
    {
        const string PropertyName = "display";
        const string BlockDisplay = "block";
        if (block is not ListItemElement)
        {
            return;
        }

        var child = block.FirstChild;
        while (child is not null)
        {
            var next = child.NextSibling;
            if (child is ListItemElement item)
            {
                Rename(item, HtmlTag.Span);
            }

            child = next;
        }

        if (_session.Tree.GetStyle(block).Box.Display.IsInline)
        {
            StyleText.Set(block, PropertyName, BlockDisplay);
        }
    }

    // Splits all elements between some neighbors and one of their ancestors, so that the elements
    // contain nothing else. The result is the outermost of these elements.
    public Node Isolate(Node first, Node last, ContainerNode ancestor)
    {
        var outer = first;
        while (outer.Parent != ancestor)
        {
            outer = outer.Parent!;
        }

        var oldPrevious = outer.PreviousSibling;
        var oldNext = outer.NextSibling;
        outer = StructureEditor.SplitBefore(first, ancestor);
        StructureEditor.SplitAfter(last, ancestor);
        if (outer.PreviousSibling != oldPrevious)
        {
            Clean(outer.PreviousSibling);
        }

        if (outer.NextSibling != oldNext)
        {
            Clean(outer.NextSibling);
        }

        return outer;
    }

    // Exchanges a line break in a text for an element. The result is the text after it, which can
    // be empty and outside the tree.
    public static Text ReplaceLineBreak(Text text, int index)
    {
        var rest = text.SplitText(index);
        rest.DeleteText(0, 1);
        rest.Parent!.InsertBefore(text.Document.CreateElement(HtmlTag.Br), rest);
        if (text.Length == 0)
        {
            text.Remove();
        }

        if (rest.Length == 0)
        {
            rest.Remove();
        }

        return rest;
    }

    // Exchanges an element for one of another kind with the same content and attributes.
    public static Element Rename(Element element, HtmlTag tag)
    {
        var replacement = element.Document.CreateElement(tag);
        foreach (var attribute in element.Attributes.Entries)
        {
            replacement.SetAttribute(attribute.Name, attribute.Value);
        }

        element.Parent!.InsertBefore(replacement, element);
        while (element.FirstChild is { } child)
        {
            replacement.AppendChild(child);
        }

        element.Remove();
        return replacement;
    }

    // Whether the block of a paragraph does not contain anything else.
    private bool IsAlone(Paragraph paragraph)
    {
        var block = paragraph.Block;
        if (block == _session.Root || _session.Tree.IsFrame(block) || DocumentParts.IsPart(block) || block is QuoteElement)
        {
            return false;
        }

        if (paragraph.Break is not null && !_session.Paragraphs.IsUseless(paragraph.Break))
        {
            return false;
        }

        foreach (var node in block.Descendants)
        {
            if (_session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol)
            {
                return false;
            }
        }

        return _session.Paragraphs.FindFirstIn(block)?.IsSame(paragraph) is true;
    }

    // Removes the rest of a split element if the user does not see anything of it.
    private void Clean(Node? rest)
    {
        if (rest is not Element element)
        {
            return;
        }

        _session.ProtectLater(element);
        if (!_session.HasVisibleContent([element]))
        {
            element.Remove();
        }
        else if (_session.Paragraphs.FindVisible(new DomPosition(element, element.GetLength())) is { } last)
        {
            // Its last line now ends together with the element.
            _session.RemoveUselessBreak(last);
        }
    }
}
