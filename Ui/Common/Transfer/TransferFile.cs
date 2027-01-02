using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;

namespace HyperText.Ui.Common.Transfer;

/// <summary>A file or a folder that the user has pasted or dropped.</summary>
public abstract class TransferFile
{
    /// <summary>The name of the file or folder itself.</summary>
    public abstract string Name { get; }

    /// <summary>Whether this is a folder.</summary>
    public abstract bool IsFolder { get; }

    internal TransferFile()
    {
    }

    /// <summary>Opens a file for reading. A folder does not support this.</summary>
    /// <returns>The content.</returns>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="System.UnauthorizedAccessException">
    /// The user does not have the right to read the file.
    /// </exception>
    public abstract Task<Stream> OpenRead();

    // The file for a form, or all files below the folder
    internal abstract Task<ImmutableArray<HostFile>> CreateHostFiles(CancellationToken cancellationToken);
}
