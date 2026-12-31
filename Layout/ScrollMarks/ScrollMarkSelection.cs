using HyperText.Style;

namespace HyperText.Layout.ScrollMarks;

// The current mark of a group, which stays the same if all boxes are created again
internal sealed class ScrollMarkSelection
{
    // The mark, or null as long as nothing has been chosen
    public StyleTarget? Mark { get; set; }

    // The place of the mark in the group, for the case that the mark disappears
    public int Index { get; set; }

    // Whether the mark stays the current one even if the content is at another place. This is so
    // after a click on it, until the user scrolls.
    public bool IsPinned { get; set; }

    // Whether the box of the group still has to scroll to the mark.
    public bool NeedsScrolling { get; set; }

    // Whether the marks stop at the places of "scroll-snap-type" then.
    public bool AppliesSnapping { get; set; } = true;
}
