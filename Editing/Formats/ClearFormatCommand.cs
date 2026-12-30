using HyperText.Editing.Commands;

namespace HyperText.Editing.Formats;

// Removes all formats from the selected text.
internal sealed class ClearFormatCommand : ContentCommand
{
    protected override void Change(EditSession session)
    {
        new FormatEditor(session).Clear();
    }
}
