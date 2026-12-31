using HyperText.Dom;
using HyperText.Editing.Commands;

namespace HyperText.Editing.Content;

// Remembers the selection of the user while a command selects and changes other parts of the
// message. If the selected content disappears, the selection is at its place.
internal sealed class SelectionHolder
{
    private readonly EditSession _session;
    private readonly DomRange _range;

    public SelectionHolder(EditSession session)
    {
        _session = session;
        _range = session.Document.CreateRange();
        _range.SetEnd(session.End.Node, session.End.Offset);
        _range.SetStart(session.Start.Node, session.Start.Offset);
    }

    // Call this once at the end of the command.
    public void Restore()
    {
        _session.Select(_range.Start, _range.End);
        _session.NormalizeSelection();
        _range.Dispose();
    }
}
