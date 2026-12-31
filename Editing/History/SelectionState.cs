using HyperText.Dom;
using HyperText.Dom.Selection;

namespace HyperText.Editing.History;

// What was selected at some time. The positions are only valid while the document is in the same
// state.
internal readonly struct SelectionState
{
    // Where the selection started, or null if nothing was selected.
    public DomPosition? Anchor { get; }

    // The end that moves
    public DomPosition? Focus { get; }

    public SelectionState(DomPosition? anchor, DomPosition? focus)
    {
        Anchor = anchor;
        Focus = focus;
    }

    public static SelectionState Create(DomSelection selection)
    {
        return new SelectionState(selection.Anchor, selection.Focus);
    }

    public void Restore(DomSelection selection)
    {
        if (Anchor is { } anchor && Focus is { } focus)
        {
            selection.SetBaseAndExtent(anchor.Node, anchor.Offset, focus.Node, focus.Offset);
        }
        else
        {
            selection.RemoveAllRanges();
        }
    }
}
