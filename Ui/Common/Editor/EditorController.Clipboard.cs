using System.Threading.Tasks;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Editor;

// The clipboard
internal partial class EditorController
{
    // What pasted content keeps of its look
    public PasteMode PasteMode { get; set; }

    public async Task Cut()
    {
        if (!HasSelection)
        {
            return;
        }

        await Copy();
        Execute(EditCommands.DeleteBackward);
    }

    public Task Paste()
    {
        return Paste(PasteMode);
    }

    public async Task Paste(PasteMode mode)
    {
        if (await Host.ReadClipboard() is not { } clipboard)
        {
            return;
        }

        // File managers add the names of the files as a text.
        if (!clipboard.Files.IsEmpty)
        {
            await InsertFiles(clipboard.Files);
            return;
        }

        if (mode is PasteMode.PlainText || !AllowFormatting)
        {
            await PasteAsPlainText();
            return;
        }

        if (await clipboard.ReadMarkup(Limits.MaximumPasteSize) is { } markup)
        {
            // Browsers copy an image together with its URI, which does not work for everybody.
            var isDone = CleanMarkup.IsSingleRemoteImage(markup) && await InsertPicture(clipboard);
            if (isDone || await InsertHtml(markup, mode))
            {
                return;
            }
        }

        if (!await InsertPicture(clipboard))
        {
            await PasteAsPlainText();
        }
    }

    public async Task PasteAsPlainText()
    {
        if (await Host.ReadClipboard() is { } clipboard && await clipboard.ReadText() is { Length: > 0 } text)
        {
            Execute(EditCommands.InsertText(text));
        }
    }

    // Inserts the picture if the source contains one that consists of pixels.
    private async Task<bool> InsertPicture(TransferSource source)
    {
        return await source.ReadPicture() is { } file && await InsertImage(file);
    }
}
