using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using HyperText.Dom;
using HyperText.Ui.Avalonia.Fields;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

/// <summary>A file or a folder of Avalonia that the user has pasted or dropped.</summary>
public sealed class StorageFile : TransferFile
{
    /// <summary>The object of Avalonia.</summary>
    public IStorageItem Item { get; }

    /// <summary>The name of the file or folder itself.</summary>
    public override string Name => Item.Name;

    /// <summary>Whether this is a folder.</summary>
    public override bool IsFolder => Item is IStorageFolder;

    internal StorageFile(IStorageItem item)
    {
        Item = item;
    }

    /// <summary>Opens a file for reading. A folder does not support this.</summary>
    /// <returns>The content.</returns>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="System.UnauthorizedAccessException">
    /// The user does not have the right to read the file.
    /// </exception>
    public override Task<Stream> OpenRead()
    {
        return ((IStorageFile)Item).OpenReadAsync();
    }

    internal static ImmutableArray<TransferFile> CreateAll(IStorageItem[]? items)
    {
        var files = ImmutableArray.CreateBuilder<TransferFile>();
        foreach (var item in items ?? [])
        {
            files.Add(new StorageFile(item));
        }

        return files.DrainToImmutable();
    }

    internal override async Task<ImmutableArray<HostFile>> CreateHostFiles(CancellationToken cancellationToken)
    {
        return Item is IStorageFolder folder
            ? await FilePicker.ReadFolder(folder, cancellationToken)
            : await FilePicker.ReadFiles([(IStorageFile)Item]);
    }
}
