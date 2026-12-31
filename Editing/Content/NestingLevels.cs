using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Content;

// Counts how many elements are inside of each other. The parser of the reader only allows a certain
// number, and moves deeper elements to other places. Replies add levels to the original, so long
// conversations come close to the limit.
internal static class NestingLevels
{
    // The number of elements around the node, including itself
    public static int Count(Node node)
    {
        var count = 0;
        for (var current = node; current is not null; current = current.Parent)
        {
            if (current is Element)
            {
                count++;
            }
        }

        return count;
    }

    // The level of the deepest element in the node
    public static int FindDeepest(Node node)
    {
        var level = Count(node);
        var deepest = level;
        var current = node;
        while (true)
        {
            if (current.FirstChild is { } child)
            {
                current = child;
                level++;
            }
            else
            {
                while (current != node && current.NextSibling is null)
                {
                    current = current.Parent!;
                    level--;
                }

                if (current == node)
                {
                    return deepest;
                }

                current = current.NextSibling!;
            }

            if (current is Element)
            {
                deepest = Math.Max(deepest, level);
            }
        }
    }

    // The level of the deepest element that a command for the selected paragraphs could move
    public static int FindDeepestSelected(EditSession session)
    {
        var start = session.Start.Node;
        var end = session.End.Node;
        var container = start;
        while (!container.Contains(end))
        {
            container = container.Parent!;
        }

        // An item of a list moves together with the lists inside of it.
        Node? item = null;
        for (var current = container; current is not null && current != session.Root; current = current.Parent)
        {
            if (current is ListItemElement)
            {
                item = current;
            }
        }

        if (item is not null || container == start || container == end)
        {
            return FindDeepest(item ?? container);
        }

        var last = FindChild(container, end);
        var deepest = 0;
        for (var child = FindChild(container, start); child is not null; child = child.NextSibling)
        {
            deepest = Math.Max(deepest, FindDeepest(child));
            if (child == last)
            {
                break;
            }
        }

        return deepest;
    }

    // The child that contains the node or is the node
    private static Node FindChild(Node container, Node node)
    {
        var child = node;
        while (child.Parent != container)
        {
            child = child.Parent!;
        }

        return child;
    }
}
