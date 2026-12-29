using System.Collections.Generic;
using Std.Html.Dom;

namespace Std.Html.Controls.Printing;

// Copies the document of a control, so that printing can use it in the background.
internal static class DocumentCopier
{
    public static Document Copy(Document document, bool isSelectionOnly)
    {
        var copy = (Document)document.Clone(true);
        copy.Address = document.Address;
        if (isSelectionOnly && document.Selection is { RangeCount: > 0 } selection && selection.GetRangeAt(0) is { IsCollapsed: false } range)
        {
            RemoveUnselected(range.Start, range.End, copy);
        }

        return copy;
    }

    // Removes everything before and after the selection. The elements around it stay, because its styles depend on them.
    private static void RemoveUnselected(DomPosition start, DomPosition end, Document copy)
    {
        if ((Node?)copy.Body is not { } body
            || FindCopy(start.Node, copy) is not { } startNode
            || FindCopy(end.Node, copy) is not { } endNode
            || !body.Contains(startNode)
            || !body.Contains(endNode))
        {
            return;
        }

        // The end comes first, because the start keeps its place then.
        using var after = copy.CreateRange();
        after.SelectContents(body);
        after.SetStart(endNode, end.Offset);
        after.DeleteContents();
        using var before = copy.CreateRange();
        before.SelectContents(body);
        before.SetEnd(startNode, start.Offset);
        before.DeleteContents();
    }

    // The node at the same place in the copy
    private static Node? FindCopy(Node node, Document copy)
    {
        var path = new Stack<int>();
        for (var current = node; current.Parent is { } parent; current = parent)
        {
            var index = 0;
            for (var previous = current.PreviousSibling; previous is not null; previous = previous.PreviousSibling)
            {
                index++;
            }

            path.Push(index);
        }

        var result = (Node?)copy;
        foreach (var index in path)
        {
            result = result?.FirstChild;
            for (var i = 0; i < index; i++)
            {
                result = result?.NextSibling;
            }
        }

        return result;
    }
}
