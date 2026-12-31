using HyperText.Dom;

namespace HyperText.Editing.Commands;

// Replaces the selection by a horizontal line. The caret is in the line of text below it at the
// end.
internal sealed class InsertHorizontalLineCommand : ContentCommand
{
    public static void Insert(EditSession session)
    {
        new ContentRemover(session).RemoveSelection();
        var content = session.Document.CreateFragment();
        content.AppendChild(session.Document.CreateElement(HtmlTag.Hr));
        new ContentInserter(session).Insert(content);
    }

    // The line, or a paragraph and the line break in it
    internal override int CountAddedLevels(EditSession session)
    {
        return 2;
    }

    protected override void Change(EditSession session)
    {
        Insert(session);
    }
}
