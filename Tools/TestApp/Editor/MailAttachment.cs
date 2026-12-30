using System.IO;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace HyperText.TestApp.Editor;

// A file that belongs to the mail, but not to its text
internal sealed class MailAttachment
{
    public string FileName { get; }

    public byte[] Data { get; }

    private MailAttachment(string fileName, byte[] data)
    {
        FileName = fileName;
        Data = data;
    }

    public static async Task<MailAttachment> Read(IStorageFile file)
    {
        await using var stream = await file.OpenReadAsync();
        using var content = new MemoryStream();
        await stream.CopyToAsync(content);
        return new MailAttachment(file.Name, content.ToArray());
    }
}
