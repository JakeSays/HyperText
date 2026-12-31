using System;
using System.IO;
using System.Threading.Tasks;

namespace HyperText.MailDownloader;

internal sealed class MessageStore
{
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private const UnixFileMode PrivateDirectory = PrivateFile | UnixFileMode.UserExecute;

    private readonly string _directory;

    public MessageStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory, PrivateDirectory);
    }

    public bool Contains(string name)
    {
        return File.Exists(GetPath(name));
    }

    public async Task Save(string name, Stream message)
    {
        var path = GetPath(name);
        var partialPath = $"{path}.partial";
        var fileOptions = new FileStreamOptions
        {
            Mode = FileMode.Create,
            Access = FileAccess.Write,
            UnixCreateMode = PrivateFile,
        };

        await using (var file = new FileStream(partialPath, fileOptions))
        {
            await message.CopyToAsync(file);
        }

        // An .eml file is therefore always a complete message, even if the process is killed.
        File.Move(partialPath, path, true);
    }

    // Part of the name comes from the server. The escaped form cannot lead to a path outside the
    // directory.
    private string GetPath(string name)
    {
        return Path.Combine(_directory, $"{Uri.EscapeDataString(name)}.eml");
    }
}
