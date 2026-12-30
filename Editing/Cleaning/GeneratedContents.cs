using System;
using System.Collections.Generic;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Boxes;

namespace HyperText.Editing.Cleaning;

// The texts and images of "::before" and "::after" on a page. The boxes already contain the numbers of counters and the right quotation
// marks, which depend on everything before them.
internal sealed class GeneratedContents
{
    private readonly Dictionary<Element, List<LayoutNode>> _contentsBefore = [];
    private readonly Dictionary<Element, List<LayoutNode>> _contentsAfter = [];

    public GeneratedContents(LayoutTree tree)
    {
        var nodes = new Stack<LayoutNode>();
        nodes.Push(tree.Root);
        while (nodes.TryPop(out var node))
        {
            if (node is { Source: Element element, PseudoElement: CssPseudoElement.Before or CssPseudoElement.After })
            {
                Add(element, node);
            }

            if (node is LayoutContainer container)
            {
                for (var i = container.Children.Count; i >= 1; i--)
                {
                    nodes.Push(container.Children[i - 1]);
                }
            }
        }
    }

    // The texts and images, or null if the element does not have such a part. The list is empty for a part that only has a background,
    // for example.
    public List<LayoutNode>? Find(Element element, CssPseudoElement part)
    {
        return GetContents(part).GetValueOrDefault(element);
    }

    private void Add(Element element, LayoutNode node)
    {
        var contents = GetContents(node.PseudoElement!.Value);
        if (!contents.TryGetValue(element, out var items))
        {
            items = [];
            contents.Add(element, items);
        }

        if (node is LayoutText or LayoutReplaced)
        {
            items.Add(node);
        }
    }

    private Dictionary<Element, List<LayoutNode>> GetContents(CssPseudoElement part)
    {
        return part switch
        {
            CssPseudoElement.Before => _contentsBefore,
            CssPseudoElement.After => _contentsAfter,
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "The part is not beside the content of its element."),
        };
    }
}
