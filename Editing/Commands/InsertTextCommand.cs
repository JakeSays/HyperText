using HyperText.Editing.History;

namespace HyperText.Editing.Commands;

// Replaces the selection by a text. Each line break in it starts a new paragraph.
internal sealed class InsertTextCommand : ContentCommand
{
    private const char LineBreak = '\n';

    private readonly string _text;
    private readonly EditStepKind _kind;

    internal override bool IsAllowedInPlainText => true;

    public InsertTextCommand(string text, EditStepKind kind)
    {
        _text = text.ReplaceLineEndings(LineBreak.ToString());
        _kind = kind;
    }

    protected override EditStepKind FindKind(EditSession session)
    {
        return session.IsCollapsed
            ? _kind
            : EditStepKind.Command;
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveSelection();
        var isFirst = true;
        foreach (var line in _text.Split(LineBreak))
        {
            if (!isFirst)
            {
                new LineEditor(session).InsertParagraph();
            }

            if (line.Length > 0)
            {
                new TextInserter(session).Insert(line);
            }

            isFirst = false;
        }
    }
}
