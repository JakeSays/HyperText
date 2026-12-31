using System;
using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Editing.Content;

// Splits, joins and removes elements. The content that the user sees stays the same.
internal sealed class StructureEditor
{
    private readonly ContentTree _tree;

    public StructureEditor(ContentTree tree)
    {
        _tree = tree;
    }

    // An empty element with the same attributes. An identifier has to be unique, so the copy does
    // not have it.
    public static Element CloneEmpty(Element element)
    {
        var clone = (Element)element.Clone(false);
        clone.RemoveAttribute(HtmlAttribute.Id);
        return clone;
    }

    // Splits all elements between a node and one of its ancestors, so that nothing is before the
    // node in them. The result is the child of the ancestor that starts with the node.
    public static Node SplitBefore(Node node, ContainerNode ancestor)
    {
        var current = node;
        while (current.Parent is Element parent && parent != ancestor)
        {
            if (current.PreviousSibling is not null)
            {
                // The new element gets the content before, so that all references to the old one
                // stay with the node.
                var clone = CloneEmpty(parent);
                parent.Parent!.InsertBefore(clone, parent);
                while (parent.FirstChild is { } child && child != current)
                {
                    clone.AppendChild(child);
                }
            }

            current = parent;
        }

        return current;
    }

    // The same for the content after the node. The result is the child of the ancestor that ends
    // with the node.
    public static Node SplitAfter(Node node, ContainerNode ancestor)
    {
        var current = node;
        while (current.Parent is Element parent && parent != ancestor)
        {
            if (current.NextSibling is not null)
            {
                var clone = CloneEmpty(parent);
                parent.Parent!.InsertBefore(clone, parent.NextSibling);
                while (current.NextSibling is { } sibling)
                {
                    clone.AppendChild(sibling);
                }
            }

            current = parent;
        }

        return current;
    }

    // Splits a text at a position in it. The result is the first node after the position in the
    // same parent, or null.
    public static Node? SplitText(DomPosition position)
    {
        if (position.Node is not Text text)
        {
            return FindChild((ContainerNode)position.Node, position.Offset);
        }

        if (position.Offset == 0)
        {
            return text;
        }

        return position.Offset == text.Length
            ? text.NextSibling
            : text.SplitText(position.Offset);
    }

    public static Node? FindChild(ContainerNode container, int index)
    {
        var child = container.FirstChild;
        for (var i = 0; i < index && child is not null; i++)
        {
            child = child.NextSibling;
        }

        return child;
    }

    // Makes the content of a paragraph direct children of its block, together with its line break.
    // The result has these children, and is empty if the paragraph is.
    public static List<Node> IsolateParagraph(Paragraph paragraph)
    {
        var first = paragraph.Leaves.Count > 0
            ? paragraph.Leaves[0]
            : paragraph.Break;
        var last = paragraph.Break ?? first;
        if (paragraph.Break is null && paragraph.Leaves.Count > 0)
        {
            last = paragraph.Leaves[^1];
        }

        if (first is null || last is null)
        {
            return [];
        }

        var start = SplitBefore(first, paragraph.Block);
        var end = SplitAfter(last, paragraph.Block);
        var nodes = new List<Node>();
        for (var node = start; node is not null; node = node.NextSibling)
        {
            nodes.Add(node);
            if (node == end)
            {
                break;
            }
        }

        return nodes;
    }

    // Puts an element around some nodes that are beside each other.
    public static void Wrap(Element wrapper, List<Node> nodes)
    {
        nodes[0].Parent!.InsertBefore(wrapper, nodes[0]);
        foreach (var node in nodes)
        {
            wrapper.AppendChild(node);
        }
    }

    // Removes an element, but not its content.
    public static void Unwrap(Element element)
    {
        var parent = element.Parent!;
        while (element.FirstChild is { } child)
        {
            parent.InsertBefore(child, element);
        }

        element.Remove();
    }

    // Removes inline elements that have become empty, starting with the given one and going
    // outwards. The result is the first element that stays.
    public ContainerNode RemoveEmptyInlines(ContainerNode start)
    {
        var current = start;
        while (current != _tree.Root && current is { Parent: { } parent } && IsWithoutContent(current) && _tree.Classify(current) is ContentKind.Inline)
        {
            current.Remove();
            current = parent;
        }

        return current;
    }

    // Removes blocks that have become empty, starting with the given one and going outwards. A
    // table keeps its cells, and everything around the place of the caret stays, too.
    public void RemoveEmptyBlocks(ContainerNode start, Node? place = null)
    {
        var current = start;
        while (current != _tree.Root
            && current is Element element
            && element.Parent is { } parent
            && !element.Contains(place)
            && IsWithoutContent(element)
            && !_tree.IsFrame(element))
        {
            element.Remove();
            current = parent;
        }
    }

    // Whether an element does not contain anything that a user could notice.
    public bool IsWithoutContent(ContainerNode container)
    {
        var paragraphs = new ParagraphFinder(_tree);
        foreach (var node in container.Descendants)
        {
            switch (_tree.Classify(node))
            {
                case ContentKind.Text:
                    if (!paragraphs.IsBlank((Text)node))
                    {
                        return false;
                    }

                    break;
                case ContentKind.LineBreak:
                case ContentKind.Symbol:
                case ContentKind.BlockSymbol:
                    return false;
                case ContentKind.Block:
                    if (_tree.HasHeightWithoutContent((Element)node))
                    {
                        return false;
                    }

                    break;
                case ContentKind.Hidden:
                case ContentKind.Inline:
                    break;
                default:
                    throw new InvalidOperationException("The kind of the content is not defined.");
            }
        }

        return true;
    }

    // Adds a line break to an empty line, which would not have a height otherwise.
    public void EnsureLine(ContainerNode container, Node? reference)
    {
        container.InsertBefore(_tree.Document.CreateElement(HtmlTag.Br), reference);
    }
}
