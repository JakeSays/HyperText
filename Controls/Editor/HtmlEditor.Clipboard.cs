using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using HyperText.Controls.Clipboard;
using HyperText.Editing.Cleaning;
using HyperText.Editing.Commands;

namespace HyperText.Controls.Editor;

// The clipboard
public partial class HtmlEditor
{
    /// <summary>Defines the property <see cref="PasteMode" />.</summary>
    public static readonly StyledProperty<PasteMode> PasteModeProperty =
        AvaloniaProperty.Register<HtmlEditor, PasteMode>(nameof(PasteMode));

    /// <summary>
    /// What pasted content keeps of its look. The default is
    /// <see cref="Editing.Cleaning.PasteMode.KeepFormatting" />.
    /// </summary>
    public PasteMode PasteMode
    {
        get => GetValue(PasteModeProperty);
        set => SetValue(PasteModeProperty, value);
    }

    /// <summary>
    /// Moves the selected part of the message to the clipboard. If nothing is selected, neither the
    /// message nor the clipboard changes.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public async Task Cut()
    {
        if (!HasSelection)
        {
            return;
        }

        await Copy();
        Execute(EditCommands.DeleteBackward);
    }

    /// <summary>
    /// Replaces the selection by the content of the clipboard: formatted text, an image, or plain
    /// text. <see cref="PasteMode" /> decides about the look. Scripts, hidden text and the like
    /// never become a part of the message.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public Task Paste()
    {
        return Paste(PasteMode);
    }

    /// <summary>
    /// Replaces the selection by the content of the clipboard, for example for a menu with several
    /// ways to paste. <see cref="PasteMode" /> does not matter here.
    /// </summary>
    /// <param name="mode">What the content keeps of its look.</param>
    /// <returns>The end of the operation.</returns>
    public async Task Paste(PasteMode mode)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clipboard)
        {
            return;
        }

        // File managers add the names of the files as a text.
        if (await clipboard.TryGetFilesAsync() is { Length: > 0 } files)
        {
            await InsertFiles([.. files]);
            return;
        }

        if (mode is PasteMode.PlainText || !AllowFormatting)
        {
            await PasteAsPlainText();
            return;
        }

        var content = await clipboard.TryGetValueAsync(ClipboardMarkup.Format);
        if (content is { Length: > 0 } && content.Length <= Limits.MaximumPasteSize)
        {
            // Browsers copy an image together with its URI, which does not work for everybody.
            var markup = ClipboardMarkup.Decode(content);
            var isDone = CleanMarkup.IsSingleRemoteImage(markup) && await PasteImage(clipboard);
            if (isDone || await InsertHtml(markup, mode))
            {
                return;
            }
        }

        if (!await PasteImage(clipboard))
        {
            await PasteAsPlainText();
        }
    }

    /// <summary>
    /// Replaces the selection by the text on the clipboard. The text gets the look of its new
    /// place. If the clipboard does not contain any text, nothing changes.
    /// </summary>
    /// <returns>The end of the operation.</returns>
    public async Task PasteAsPlainText()
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard && await clipboard.TryGetTextAsync() is { Length: > 0 } text)
        {
            Execute(EditCommands.InsertText(text));
        }
    }

    private async Task<bool> PasteImage(IClipboard clipboard)
    {
        if (await clipboard.TryGetBitmapAsync() is not { } bitmap)
        {
            return false;
        }

        using (bitmap)
        {
            return await InsertBitmap(bitmap);
        }
    }

    private static byte[] Encode(Bitmap bitmap)
    {
        using var content = new MemoryStream();
        bitmap.Save(content, PngBitmapEncoderOptions.Default);
        return content.ToArray();
    }
}
