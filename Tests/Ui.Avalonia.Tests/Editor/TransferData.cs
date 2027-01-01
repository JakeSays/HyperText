using System.IO;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using HyperText.Ui.Avalonia.Transfer;
using Xunit;

namespace HyperText.Ui.Avalonia.Tests.Editor;

// Content for the clipboard, and for dragging
internal static class TransferData
{
    // A picture with 100 x 50 pixels
    public const string Picture =
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"100\" height=\"50\"><rect width=\"100\" height=\"50\"/></svg>";

    // Programs offer their content in several forms.
    public static DataTransfer Create(string? text, string? markup = null)
    {
        var item = new DataTransferItem();
        if (text is not null)
        {
            item.SetText(text);
        }

        if (markup is not null)
        {
            item.Set(ClipboardMarkup.Format, Encoding.UTF8.GetBytes(markup));
        }

        var data = new DataTransfer();
        data.Add(item);
        return data;
    }

    // Creates files with these contents in a folder. The name of the first one is "0.txt".
    public static async Task<DataTransfer> CreateFiles(Control control, string folder, params string[] contents)
    {
        var data = new DataTransfer();
        for (var i = 0; i < contents.Length; i++)
        {
            var path = Path.Combine(folder, $"{i}.txt");
            await File.WriteAllTextAsync(path, contents[i], TestContext.Current.CancellationToken);
            var file = await TopLevel.GetTopLevel(control)!.StorageProvider.TryGetFileFromPathAsync(path);
            var item = new DataTransferItem();
            item.SetFile(file);
            data.Add(item);
        }

        return data;
    }
}
