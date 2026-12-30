namespace HyperText.Editing.Commands;

// Starts a new paragraph, or only a new line in the same one.
internal sealed class InsertLineCommand : ContentCommand
{
    private readonly bool _isParagraph;

    internal override bool IsAllowedInPlainText => true;

    public InsertLineCommand(bool isParagraph)
    {
        _isParagraph = isParagraph;
    }

    protected override void Change(EditSession session)
    {
        var replacesSelection = !session.IsCollapsed;
        new ContentRemover(session).RemoveSelection();
        var formats = session.Pending.FindAll(session.Start);
        var editor = new LineEditor(session);
        if (_isParagraph)
        {
            editor.InsertParagraph(!replacesSelection);
        }
        else
        {
            editor.InsertBreak();
        }

        session.Pending.SetAll(session.Start, formats);
    }
}
