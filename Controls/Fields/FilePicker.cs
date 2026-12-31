using System;
using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Uris;

namespace HyperText.Controls.Fields;

// Lets the user choose the files for a form in a dialog box of the system. Nobody reads their
// content before the host sends the form.
internal static class FilePicker
{
    // The result is empty if the user has only closed the dialog box.
    public static async Task<ImmutableArray<HostFile>> ChooseFiles(IStorageProvider storage, InputElement field, FieldLabels labels)
    {
        if (!storage.CanOpen)
        {
            return [];
        }

        var filter = FileFilter.Create(field.GetAttribute(HtmlAttribute.Accept) ?? "", labels);
        var options = new FilePickerOpenOptions
        {
            Title = field.IsMultiple
                ? labels.ChooseFiles
                : labels.ChooseFile,
            AllowMultiple = field.IsMultiple,
            FileTypeFilter = filter.IsEmpty
                ? null
                : filter,
        };
        return await ReadFiles([.. await storage.OpenFilePickerAsync(options)]);
    }

    public static async Task<ImmutableArray<HostFile>> ReadFiles(ImmutableArray<IStorageFile> items)
    {
        var files = ImmutableArray.CreateBuilder<HostFile>(items.Length);
        foreach (var item in items)
        {
            files.Add(await CreateFile(item, ""));
        }

        return files.MoveToImmutable();
    }

    // The result contains all files below the directory. It is empty if the user has only closed
    // the dialog box.
    public static async Task<ImmutableArray<HostFile>> ChooseFolder(IStorageProvider storage, FieldLabels labels, CancellationToken cancellationToken)
    {
        if (!storage.CanPickFolder)
        {
            return [];
        }

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = labels.ChooseFolder });
        return folders.Count == 0
            ? []
            : await ReadFolder(folders[0], cancellationToken);
    }

    // All files below the directory
    public static async Task<ImmutableArray<HostFile>> ReadFolder(IStorageFolder folder, CancellationToken cancellationToken)
    {
        var files = ImmutableArray.CreateBuilder<HostFile>();
        await AddFiles(folder, folder.Name, files, cancellationToken);
        return files.DrainToImmutable();
    }

    // The path starts with the name of the directory that the user has chosen.
    private static async Task AddFiles(IStorageFolder folder, string path, ImmutableArray<HostFile>.Builder files, CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var item in folder.GetItemsAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var itemPath = $"{path}/{item.Name}";
                if (item is IStorageFile file)
                {
                    files.Add(await CreateFile(file, itemPath));
                }
                else if (item is IStorageFolder child && !IsLink(child))
                {
                    await AddFiles(child, itemPath, files, cancellationToken);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The user is not allowed to see this directory. All others still count.
        }
    }

    // A link can lead back to a directory around it.
    private static bool IsLink(IStorageFolder folder)
    {
        return folder.TryGetLocalPath() is { } path && new DirectoryInfo(path).LinkTarget is not null;
    }

    private static async Task<HostFile> CreateFile(IStorageFile file, string relativePath)
    {
        var properties = await file.GetBasicPropertiesAsync();
        return new HostFile(
            file.Name,
            FileTypes.FindMediaType(file.Name),
            (long)(properties.Size ?? 0),
            () => Open(file),
            properties.DateModified,
            relativePath);
    }

    private static Stream Open(IStorageFile file)
    {
        // On phones, a file does not have a path. The other thread avoids that this one waits for
        // itself.
        return file.TryGetLocalPath() is { } path
            ? File.OpenRead(path)
            : Task.Run(file.OpenReadAsync).GetAwaiter().GetResult();
    }
}
