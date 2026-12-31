using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Inline;

namespace HyperText.Layout.ScrollMarks;

// If scroll marks work like tabs, only the content of the current one is there for the keyboard and
// for screen readers.
internal sealed class InactiveTabs
{
    private readonly HashSet<Element> _elements = [];

    // Everything in the columns of other marks. Something in several columns is not in this list if
    // one of them is the current column.
    private readonly HashSet<LayoutNode> _nodes = [];

    private InactiveTabs()
    {
    }

    public static InactiveTabs Find(ScrollMarkStore marks)
    {
        var tabs = new InactiveTabs();
        foreach (var list in marks.Lists)
        {
            if (list.HasTabs)
            {
                tabs.Add(list, marks.GetSelection(list.Key));
            }
        }

        return tabs;
    }

    // Whether an element with a mark of its own is the content of another tab. This does not apply
    // to the elements in it.
    public bool Contains(Element element)
    {
        return _elements.Contains(element);
    }

    // Whether a box or an inline element is only in other columns than the current one.
    public bool Contains(LayoutNode node)
    {
        return _nodes.Contains(node);
    }

    private void Add(ScrollMarkList list, ScrollMarkSelection selection)
    {
        LayoutBlock? columnBox = null;
        foreach (var mark in list.Marks)
        {
            if (mark.ColumnIndex is not null)
            {
                columnBox = mark.Destination as LayoutBlock;
            }
            else if (mark.Target != selection.Mark)
            {
                _elements.Add(mark.Target.Element);
            }
        }

        // If the current mark is not that of a column, all columns are equal.
        if (columnBox is not null && selection.Mark is { ColumnIndex: { } currentColumn })
        {
            AddColumns(columnBox, currentColumn);
        }
    }

    private void AddColumns(LayoutBlock box, int currentColumn)
    {
        var index = 0;
        BoxFragment? current = null;
        foreach (var child in box.LastResult?.Box.OriginalChildren ?? [])
        {
            if (child.Fragment.Node != box.ColumnContent)
            {
                continue;
            }

            if (index == currentColumn)
            {
                current = child.Fragment;
            }
            else
            {
                Visit(child.Fragment, static (nodes, node) => nodes.Add(node));
            }

            index++;
        }

        if (current is not null)
        {
            Visit(current, static (nodes, node) => nodes.Remove(node));
        }
    }

    private void Visit(BoxFragment box, Action<HashSet<LayoutNode>, LayoutNode> action)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in box.Children)
        {
            action(_nodes, child.Fragment.Node);
            Visit(child.Fragment, action);
        }

        foreach (var item in box.Lines)
        {
            if (item.Kind is LineItemKind.Text or LineItemKind.Box)
            {
                VisitInlineNodes(item.Node, action);
            }

            if (item is { Kind: LineItemKind.Box, Box: { IsInlineBox: false } innerBox })
            {
                Visit(innerBox, action);
            }
        }
    }

    // Many inline elements do not have a box of their own on the page.
    private void VisitInlineNodes(LayoutNode start, Action<HashSet<LayoutNode>, LayoutNode> action)
    {
        action(_nodes, start);
        for (var node = start.Parent; node is not null and not LayoutBox; node = node.Parent)
        {
            action(_nodes, node);
        }
    }
}
