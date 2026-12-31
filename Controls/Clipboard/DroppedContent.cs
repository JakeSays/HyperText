using System.Collections.Immutable;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

namespace HyperText.Controls.Clipboard;

// What the user has dropped. The platform only offers this during the event, so everything has to
// be read at once.
internal sealed class DroppedContent
{
    public ImmutableArray<IStorageItem> Files { get; }

    // In the form of the platform, or null
    public byte[]? Markup { get; }

    public Bitmap? Picture { get; }

    public string? Text { get; }

    private DroppedContent(IDataTransfer data, int maximumMarkupSize)
    {
        Files = [.. data.TryGetFiles() ?? []];
        if (!Files.IsEmpty)
        {
            return;
        }

        var markup = data.TryGetValue(ClipboardMarkup.Format);
        Markup = markup is { Length: > 0 } && markup.Length <= maximumMarkupSize
            ? markup
            : null;
        Picture = data.TryGetBitmap();
        Text = data.TryGetText();
    }

    // Whether there is anything that a message can contain.
    public static bool IsUsable(IDataTransfer data)
    {
        return data.Contains(DataFormat.File)
            || data.Contains(ClipboardMarkup.Format)
            || data.Contains(DataFormat.Bitmap)
            || data.Contains(DataFormat.Text);
    }

    public static DroppedContent Read(IDataTransfer data, int maximumMarkupSize)
    {
        return new DroppedContent(data, maximumMarkupSize);
    }
}
