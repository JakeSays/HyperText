using Std.Html.Editing.Commands;

namespace Std.Html.Editing.Typing;

// Replaces the paragraph with the caret by a horizontal line. The caret is in the line of text below it at the end.
internal sealed class TypedLineCommand : ContentCommand
{
    protected override void Change(EditSession session)
    {
        new ContentRemover(session).RemoveParagraphContent();
        InsertHorizontalLineCommand.Insert(session);
    }
}
