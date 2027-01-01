using System.IO;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

// Offers content of a document to other programs, on the clipboard or while the user drags it.
internal static class TransferItems
{
    public static DataTransfer Create(TransferContent content)
    {
        var item = new DataTransferItem();
        item.SetText(content.Text);
        if (content.Markup is { } markup)
        {
            item.Set(ClipboardMarkup.Format, ClipboardMarkup.Encode(markup));
        }

        if (content.Picture is { } picture)
        {
            using var stream = new MemoryStream(picture);
            item.SetBitmap(new Bitmap(stream));
        }

        var data = new DataTransfer();
        data.Add(item);
        return data;
    }
}
