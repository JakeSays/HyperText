using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Snapping;
using HyperText.Painting.Scrolling;
using HyperText.Style.Selectors;

namespace HyperText.Painting.ScrollMarks;

// Finds out after a layout which scroll marks are the current ones, and which scroll buttons still have an effect.
internal sealed class ScrollMarkUpdater
{
    private readonly LayoutTree _tree;
    private readonly ScrollMarkStore _store;

    private ScrollMarkUpdater(LayoutTree tree, ScrollMarkStore store)
    {
        _tree = tree;
        _store = store;
    }

    // The result tells whether another layout is necessary, because styles or scroll positions have changed.
    public static bool Update(LayoutTree tree, ScrollMarkStore store)
    {
        if (!tree.HasScrollParts)
        {
            return false;
        }

        var finder = new ScrollMarkFinder(tree);
        store.ChangeContent(finder.Lists, finder.Buttons);

        // The marks of columns only exist after the next layout.
        return finder.UpdateColumnCounts() || new ScrollMarkUpdater(tree, store).Update();
    }

    private bool Update()
    {
        // On paper, nobody can scroll, so this is always the start of the content.
        if (_tree.IsPrint || _tree.Root.LastResult?.Box is not { } page)
        {
            return ShowStart();
        }

        var scrollers = new PageScrollers(page);
        if (!_store.HasChanged)
        {
            var hasChanged = UpdateButtons(scrollers);
            var selector = new ScrollMarkSelector(_tree, page, scrollers, _store);
            foreach (var list in _store.Lists)
            {
                hasChanged |= UpdateSelection(list, selector);
            }

            hasChanged |= UpdateFocus();
            if (hasChanged)
            {
                _store.HasChanged = true;
                return true;
            }
        }

        var hasScrolled = false;
        foreach (var list in _store.Lists)
        {
            hasScrolled |= ShowSelection(list, page, scrollers);
        }

        return hasScrolled;
    }

    private bool ShowStart()
    {
        if (_store.HasChanged)
        {
            return false;
        }

        var hasChanged = false;
        foreach (var button in _store.Buttons)
        {
            var isEnabled = button.Owner is { IsScrollContainer: true } && (button.Direction.Left > LayoutUnit.Zero || button.Direction.Top > LayoutUnit.Zero);
            hasChanged |= ChangeButton(button, isEnabled);
        }

        foreach (var list in _store.Lists)
        {
            hasChanged |= ChangeStates(list, list.Marks.FirstOrDefault());
        }

        _store.HasChanged = hasChanged;
        return hasChanged;
    }

    private bool UpdateButtons(PageScrollers scrollers)
    {
        var hasChanged = false;
        foreach (var button in _store.Buttons)
        {
            hasChanged |= ChangeButton(button, FindState(button, scrollers) is { } state && button.CanScroll(state));
        }

        return hasChanged;
    }

    private ScrollState? FindState(ScrollButton button, PageScrollers scrollers)
    {
        if (button.Owner is not { } box)
        {
            return null;
        }

        return box.IsDocumentElement
            ? WindowScrolling.CreateState(_tree)
            : scrollers.Find(new ScrollTarget(box))?.State;
    }

    private bool ChangeButton(ScrollButton button, bool isEnabled)
    {
        var state = isEnabled
            ? PartState.None
            : PartState.Disabled;
        return _tree.Engine.ChangePartState(button.Target, PartState.Disabled, state);
    }

    private bool UpdateSelection(ScrollMarkList list, ScrollMarkSelector selector)
    {
        var selection = _store.GetSelection(list.Key);
        var previousMark = selection.Mark;
        var mark = selection.IsPinned
            ? FindPinnedMark(list, selection)
            : selector.Choose(list.Marks);
        if (mark is null && list.Marks.Count > 0 && previousMark is { } target)
        {
            // Nothing is better than the last one.
            mark = list.Find(target);
        }

        selection.Mark = mark?.Target;
        selection.Index = mark is null
            ? 0
            : list.Marks.IndexOf(mark);
        if (selection.Mark != previousMark)
        {
            selection.NeedsScrolling = true;
            selection.AppliesSnapping = true;
            _store.MoveFocus(list, previousMark, mark);
        }

        return ChangeStates(list, mark);
    }

    // If the mark does not exist anymore, the one at the same place in the group replaces it.
    private static ScrollMark? FindPinnedMark(ScrollMarkList list, ScrollMarkSelection selection)
    {
        if (selection.Mark is { } target && list.Find(target) is { } mark)
        {
            return mark;
        }

        return list.Marks.Count == 0
            ? null
            : list.Marks[int.Min(selection.Index, list.Marks.Count - 1)];
    }

    // A button that does not have an effect anymore loses the focus, and so does everything that is not displayed anymore.
    private bool UpdateFocus()
    {
        if (_store.Focus is { } focus)
        {
            var isButton = _store.FindButton(focus.Part) is not null && (_tree.Engine.FindPartState(focus.Part) & PartState.Disabled) == 0;
            if (!isButton && _store.FindList(focus.Part) is null)
            {
                _store.RemoveFocus();
            }
        }

        var visibleFocus = _tree.Document.HasFocus
            ? _store.Focus
            : null;
        return _tree.Engine.ChangePartFocus(visibleFocus);
    }

    private bool ChangeStates(ScrollMarkList list, ScrollMark? current)
    {
        var hasChanged = false;
        foreach (var mark in list.Marks)
        {
            var state = PartState.None;
            if (current is not null)
            {
                state = CompareInDocument(mark, current) switch
                {
                    < 0 => PartState.BeforeCurrent,
                    0 => PartState.Current,
                    > 0 => PartState.AfterCurrent,
                };
            }

            hasChanged |= _tree.Engine.ChangePartState(mark.Target, PartState.Marks, state);
        }

        return hasChanged;
    }

    // The columns of an element are before everything in it. The order in the group can be another one.
    private int CompareInDocument(ScrollMark first, ScrollMark second)
    {
        if (first == second)
        {
            return 0;
        }

        var difference = _tree.GetPlaceInOrder(first.Origin).CompareTo(_tree.GetPlaceInOrder(second.Origin));
        return difference == 0
            ? (first.ColumnIndex ?? int.MaxValue).CompareTo(second.ColumnIndex ?? int.MaxValue)
            : difference;
    }

    // Scrolls the box of a group so that the user can see the current mark.
    private bool ShowSelection(ScrollMarkList list, BoxFragment page, PageScrollers scrollers)
    {
        var selection = _store.GetSelection(list.Key);
        if (!selection.NeedsScrolling || list.Group is not { } group || selection.Mark is not { } target || list.Find(target) is not { } mark)
        {
            return false;
        }

        selection.NeedsScrolling = false;
        if (scrollers.Find(new ScrollTarget(group)) is not { } container
            || new ContentAreaFinder(container.Fragment, container.Offset, new HashSet<LayoutNode> { mark.Node }).Find(mark.Node, null) is not { } area)
        {
            return false;
        }

        var style = mark.Node.Style;
        var movement = new ScrollMovement(
            area.Expand(ScrollPlacements.FindMargins(style)),
            FindPlacement(true),
            FindPlacement(false),
            LayoutUnit.Zero);
        movement.MoveAll(scrollers, group, group);
        var hasChanged = false;
        foreach (var step in movement.Steps)
        {
            // Only a control can move something step by step.
            if (step.IsSmooth && _tree.VisibleArea is not null)
            {
                _store.SmoothSteps.Add(step);
                continue;
            }

            _tree.ScrollPositions.ChangeSnapTargets(step.Box, step.Targets);
            _tree.ScrollPositions.Change(step.Box, step.Position);
            hasChanged = true;
        }

        return hasChanged;

        ScrollPlacement FindPlacement(bool isHorizontal)
        {
            return selection.AppliesSnapping && SnapType.Create(group.Style).Includes(isHorizontal) && ScrollPlacements.HasInlineAlignment(style)
                ? ScrollPlacements.FindForMark(style, isHorizontal)
                : ScrollPlacement.Nearest;
        }
    }
}
