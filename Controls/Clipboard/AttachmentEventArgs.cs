using System;
using System.Collections.Immutable;
using Avalonia.Platform.Storage;

namespace Std.Html.Controls.Clipboard;

/// <summary>Files that the user has dropped or pasted into a message, but that cannot be a part of its text.</summary>
public sealed class AttachmentEventArgs : EventArgs
{
    /// <summary>The files and folders. The host decides what to do with them, and usually attaches them to the mail.</summary>
    public ImmutableArray<IStorageItem> Items { get; }

    internal AttachmentEventArgs(ImmutableArray<IStorageItem> items)
    {
        Items = items;
    }
}
