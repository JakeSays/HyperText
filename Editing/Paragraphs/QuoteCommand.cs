using HyperText.Editing.Commands;
using HyperText.Editing.Content;

namespace HyperText.Editing.Paragraphs;

// Puts the selected paragraphs into a quote, or moves them out of one.
internal sealed class QuoteCommand : ContentCommand
{
    internal override bool IsAllowedInPlainText => true;

    // The quote and a paragraph in it. Moving content out of a quote is always possible.
    internal override int CountAddedLevels(EditSession session)
    {
        const int LevelCount = 2;
        var editor = new QuoteEditor(session);
        return new BlockEditor(session).FindSelected().TrueForAll(paragraph => editor.FindQuote(paragraph) is not null)
            ? 0
            : LevelCount;
    }

    protected override void Change(EditSession session)
    {
        var editor = new QuoteEditor(session);
        var blocks = new BlockEditor(session);
        var paragraphs = blocks.PrepareSelected();
        if (paragraphs.TrueForAll(paragraph => editor.FindQuote(paragraph) is not null))
        {
            blocks.ChangeSelected(editor.Lift);
            return;
        }

        var keeper = new SelectionKeeper(session);
        editor.Wrap(paragraphs);
        keeper.Restore();
    }
}
