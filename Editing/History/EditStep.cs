using System.Collections.Generic;

namespace HyperText.Editing.History;

// Everything that a single "undo" reverses
internal sealed class EditStep
{
    public EditStepKind Kind { get; }

    public List<EditChange> Changes { get; }

    public SelectionState SelectionBefore { get; }

    public SelectionState SelectionAfter { get; private set; }

    // About how much memory the step keeps, in bytes
    public long Size { get; private set; }

    public EditStep(EditStepKind kind, List<EditChange> changes, SelectionState selectionBefore, SelectionState selectionAfter)
    {
        Kind = kind;
        Changes = changes;
        SelectionBefore = selectionBefore;
        SelectionAfter = selectionAfter;
        Size = Measure(changes);
    }

    // Adds the step that directly follows this one.
    public void Join(EditStep next)
    {
        Changes.AddRange(next.Changes);
        SelectionAfter = next.SelectionAfter;
        Size += next.Size;
    }

    public void Undo()
    {
        for (var i = Changes.Count; i >= 1; i--)
        {
            Changes[i - 1].Undo();
        }
    }

    public void Redo()
    {
        foreach (var change in Changes)
        {
            change.Redo();
        }
    }

    private static long Measure(List<EditChange> changes)
    {
        var size = 0L;
        foreach (var change in changes)
        {
            size += change.Size;
        }

        return size;
    }
}
