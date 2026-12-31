using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Layout.ScrollMarks;

// All scroll marks of a group, of which one is the current mark. If the box is missing, these are
// the links in an element with the property "scroll-target-group".
internal sealed class ScrollMarkList
{
    // The group as a part of the element that scrolls, or the element around the links
    public StyleTarget Key { get; }

    // The box with the marks
    public LayoutBox? Group { get; }

    // The box whose content the marks stand for
    public LayoutBox? Owner { get; }

    // Whether the marks work like the tabs of a dialog, and not like links.
    public bool HasTabs { get; }

    // The marks in the order of the group
    public List<ScrollMark> Marks { get; } = [];

    public ScrollMarkList(StyleTarget key, LayoutBox? group, LayoutBox? owner, bool hasTabs)
    {
        Key = key;
        Group = group;
        Owner = owner;
        HasTabs = hasTabs;
    }

    public ScrollMark? Find(StyleTarget target)
    {
        return Marks.Find(mark => mark.Target == target);
    }

    // The mark after or before another one. The last mark is before the first one.
    public ScrollMark? FindNeighbor(StyleTarget target, int distance)
    {
        var index = Marks.FindIndex(mark => mark.Target == target);
        return index < 0
            ? null
            : Marks[(index + distance + Marks.Count) % Marks.Count];
    }
}
