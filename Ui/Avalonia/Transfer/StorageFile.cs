using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using HyperText.Dom;
using HyperText.Ui.Avalonia.Fields;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Avalonia.Transfer;

// A file or a folder of Avalonia
internal sealed class StorageFile : TransferFile
{
    public IStorageItem Item { get; }

    public override string Name => Item.Name;

    public override bool IsFolder => Item is IStorageFolder;

    public StorageFile(IStorageItem item)
    {
        Item = item;
    }

    public static ImmutableArray<TransferFile> CreateAll(IStorageItem[]? items)
    {
        var files = ImmutableArray.CreateBuilder<TransferFile>();
        foreach (var item in items ?? [])
        {
            files.Add(new StorageFile(item));
        }

        return files.DrainToImmutable();
    }

    public override Task<Stream> OpenRead()
    {
        return ((IStorageFile)Item).OpenReadAsync();
    }

    public override async Task<ImmutableArray<HostFile>> CreateHostFiles(CancellationToken cancellationToken)
    {
        return Item is IStorageFolder folder
            ? await FilePicker.ReadFolder(folder, cancellationToken)
            : await FilePicker.ReadFiles([(IStorageFile)Item]);
    }
}
