using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;

namespace HyperText.Editing.Formats;

// Joins equal elements and texts that are beside each other, so that repeated commands do not pile
// up elements.
internal sealed class NeighborJoiner
{
    private readonly ContentTree _tree;

    // The new places of all texts that became a part of another one
    private readonly Dictionary<Node, DomPosition> _newPlaces = [];

    public NeighborJoiner(ContentTree tree)
    {
        _tree = tree;
    }

    // Starts with a text or symbol, and continues with the inline elements around it.
    public void Join(Node leaf)
    {
        var node = leaf;
        while (node.Parent is { } parent)
        {
            if (node.PreviousSibling is { } previous && CanJoin(previous, node))
            {
                Join(previous, node);
                node = previous;
            }

            if (node.NextSibling is { } next && CanJoin(node, next))
            {
                Join(node, next);
            }

            if (parent == _tree.Root || _tree.Classify(parent) is not ContentKind.Inline)
            {
                return;
            }

            node = parent;
        }
    }

    // Finds the place of a position in a text from before.
    public DomPosition FindNewPosition(DomPosition position)
    {
        var result = position;
        while (_newPlaces.TryGetValue(result.Node, out var place))
        {
            result = new DomPosition(place.Node, place.Offset + result.Offset);
        }

        return result;
    }

    private bool CanJoin(Node first, Node second)
    {
        if (first is Text && second is Text)
        {
            return true;
        }

        return first is HtmlElement firstElement
            && second is HtmlElement secondElement
            && firstElement.Tag == secondElement.Tag
            && firstElement.Attributes.Id is null
            && _tree.Classify(first) is ContentKind.Inline
            && AreEqual(firstElement.Attributes, secondElement.Attributes);
    }

    private static bool AreEqual(AttributeSet first, AttributeSet second)
    {
        if (first.Entries.Length != second.Entries.Length)
        {
            return false;
        }

        foreach (var entry in first.Entries)
        {
            if (second.GetValue(entry.Name) != entry.Value)
            {
                return false;
            }
        }

        return true;
    }

    // Moves the content of the second node into the first one.
    private void Join(Node first, Node second)
    {
        if (first is Text firstText)
        {
            _newPlaces[second] = new DomPosition(firstText, firstText.Length);
            firstText.InsertText(firstText.Length, ((Text)second).Data);
            second.Remove();
            return;
        }

        var container = (ContainerNode)first;
        var last = container.LastChild;
        while (((ContainerNode)second).FirstChild is { } child)
        {
            container.AppendChild(child);
        }

        second.Remove();
        if (last is { NextSibling: { } next } && CanJoin(last, next))
        {
            Join(last, next);
        }
    }
}
