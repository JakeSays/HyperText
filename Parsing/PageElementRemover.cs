using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Parsing;

// The HTML parser ignores the tags of html, head and body inside of a page. The XML parser creates elements for them, so a
// range has to remove these, but keeps what is in them.
internal static class PageElementRemover
{
    // Such an element can only be at the top or inside of another one.
    public static void Remove(DocumentFragment fragment)
    {
        var pending = new Stack<Node>();
        PushChildren(pending, fragment);
        while (pending.TryPop(out var node))
        {
            if (node is not Element { Tag: HtmlTag.Html or HtmlTag.Head or HtmlTag.Body } element)
            {
                continue;
            }

            PushChildren(pending, element);
            while (element.FirstChild is { } child)
            {
                fragment.InsertBefore(child, element);
            }

            fragment.RemoveChild(element);
        }
    }

    private static void PushChildren(Stack<Node> pending, ContainerNode parent)
    {
        foreach (var child in parent.Children)
        {
            pending.Push(child);
        }
    }
}
