using System;
using System.Collections.Immutable;
using Avalonia.Platform.Storage;

namespace HyperText.Ui.Avalonia.Transfer;

/// <summary>
/// Files that the user has dropped or pasted into a document, but that cannot be a part of its
/// text.
/// </summary>
public sealed class FilesReceivedEventArgs : EventArgs
{
    /// <summary>The files and folders. The host decides what to do with them.</summary>
    public ImmutableArray<IStorageItem> Items { get; }

    /// <summary>Creates the data of the event, for a control that receives files itself.</summary>
    /// <param name="items">The files and folders.</param>
    public FilesReceivedEventArgs(ImmutableArray<IStorageItem> items)
    {
        Items = items;
    }
}
