using System;
using System.Collections.Generic;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// The "selectedcontent" elements of a list. They contain a copy of the option that is chosen, for a
// button that stands for the closed list.
internal static class SelectedContents
{
    // Finds the elements that have to contain a copy. A list with several choices does not have
    // any.
    public static List<SelectedContentElement> Find(SelectElement select)
    {
        var found = new List<SelectedContentElement>();
        if (select.IsMultiple)
        {
            return found;
        }

        var node = select.FirstChild;
        while (node is not null)
        {
            if (node is SelectedContentElement element)
            {
                found.Add(element);
            }

            // A copy inside of an option or of another copy would contain itself.
            node = node is SelectedContentElement or OptionElement or SelectElement
                ? node.GetNextSkippingChildren(select)
                : node.GetNext(select);
        }

        return found;
    }

    // Whether new nodes contain an element that needs a copy.
    public static bool IsInside(ReadOnlySpan<Node> nodes)
    {
        foreach (var node in nodes)
        {
            for (var item = node; item is not null; item = item.GetNext(node))
            {
                if (item is SelectedContentElement)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static void Fill(SelectedContentElement target, Element? option)
    {
        using var operation = ChangeOperation.Begin();
        var fragment = target.Document.CreateFragment();
        if (option is not null)
        {
            foreach (var child in option.Children)
            {
                fragment.AppendChildUnchecked(child.CloneInto(target.Document, true, null));
            }
        }

        target.ReplaceChildren(fragment);
    }
}
