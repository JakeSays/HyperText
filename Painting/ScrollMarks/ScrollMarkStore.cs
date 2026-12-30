using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Scrolling;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Painting.ScrollMarks;

// Remembers which scroll marks are the current ones, and which scroll button or mark has the focus.
internal sealed class ScrollMarkStore
{
    private readonly Dictionary<StyleTarget, ScrollMarkSelection> _selections = [];

    // Where the content of boxes will be after a smooth movement. The marks already show this place.
    private readonly Dictionary<ScrollTarget, PhysicalOffset> _destinations = [];

    // The groups and buttons after the last layout
    public List<ScrollMarkList> Lists { get; private set; } = [];

    public List<ScrollButton> Buttons { get; private set; } = [];

    // The button or mark with the focus, or null
    public PartFocus? Focus { get; private set; }

    // Whether marks or buttons have changed in this frame. As in Chrome, this happens only once in a frame, so that styles that depend on it cannot change back and forth.
    public bool HasChanged { get; set; }

    // The movements in groups that have to be smooth, which only the control can do
    public List<ScrollStep> SmoothSteps { get; } = [];

    public ScrollMarkSelection GetSelection(StyleTarget group)
    {
        if (!_selections.TryGetValue(group, out var selection))
        {
            selection = new ScrollMarkSelection();
            _selections.Add(group, selection);
        }

        return selection;
    }

    public void ChangeContent(List<ScrollMarkList> lists, List<ScrollButton> buttons)
    {
        Lists = lists;
        Buttons = buttons;
    }

    public void FinishFrame()
    {
        HasChanged = false;
    }

    public ScrollMarkList? FindList(StyleTarget mark)
    {
        return Lists.Find(list => list.Find(mark) is not null);
    }

    public ScrollButton? FindButton(StyleTarget target)
    {
        return Buttons.Find(button => button.Target == target);
    }

    // The box or inline element of a button or mark, or null if it is not displayed
    public LayoutNode? FindNode(StyleTarget target)
    {
        return FindButton(target)?.Node ?? FindList(target)?.Find(target)?.Node;
    }

    // Makes a mark the current one until the user scrolls.
    public void Pin(ScrollMarkList list, ScrollMark mark, bool appliesSnapping)
    {
        var selection = GetSelection(list.Key);
        selection.NeedsScrolling |= selection.Mark != mark.Target;
        MoveFocus(list, selection.Mark, mark);
        selection.Mark = mark.Target;
        selection.Index = list.Marks.IndexOf(mark);
        selection.IsPinned = true;
        selection.AppliesSnapping = appliesSnapping;
    }

    // Moves the focus to a button or mark. The document must not have an element with the focus then.
    public void ChangeFocus(StyleTarget part, bool isVisible)
    {
        var group = FindList(part)?.Key;
        Focus = new PartFocus(part, group, group?.Element ?? part.Element, isVisible);
    }

    // The result tells whether a button or mark had the focus.
    public bool RemoveFocus()
    {
        var hadFocus = Focus is not null;
        Focus = null;
        return hadFocus;
    }

    // If the current mark of a group has the focus, the next one gets it.
    public void MoveFocus(ScrollMarkList list, StyleTarget? previousMark, ScrollMark? mark)
    {
        if (Focus is not { } focus || focus.Part != previousMark || focus.Group != list.Key)
        {
            return;
        }

        Focus = mark is null
            ? null
            : new PartFocus(mark.Target, focus.Group, focus.Owner, focus.IsVisible);
    }

    // The content of a box moves because of something else than its marks, so its position decides about the current one again.
    public void Release(LayoutBox box)
    {
        foreach (var list in Lists)
        {
            if (list.Owner == box)
            {
                GetSelection(list.Key).IsPinned = false;
            }
        }
    }

    // Changes where the content of a box will be after a movement, or removes this if the position is null.
    public void ChangeDestination(ScrollTarget box, PhysicalOffset? position)
    {
        if (position is { } destination)
        {
            _destinations[box] = destination;
        }
        else
        {
            _destinations.Remove(box);
        }
    }

    public PhysicalOffset? FindDestination(LayoutBox box)
    {
        return _destinations.TryGetValue(new ScrollTarget(box), out var position)
            ? position
            : null;
    }
}
