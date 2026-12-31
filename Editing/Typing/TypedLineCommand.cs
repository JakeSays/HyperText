using HyperText.Editing.Commands;

namespace HyperText.Editing.Typing;

// Replaces the paragraph with the caret by a horizontal line. The caret is in the line of text
// below it at the end.
internal sealed class TypedLineCommand : ContentCommand
{
    // The line, or a paragraph and the line break in it
    internal override int CountAddedLevels(EditSession session)
    {
        return 2;
    }

    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveParagraphContent();
        InsertHorizontalLineCommand.Insert(session);
    }
}
