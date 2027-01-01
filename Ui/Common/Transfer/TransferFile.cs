using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;

namespace HyperText.Ui.Common.Transfer;

// A file or a folder that the user has pasted or dropped
internal abstract class TransferFile
{
    public abstract string Name { get; }

    public abstract bool IsFolder { get; }

    // The content of a file. The method throws an IOException or an UnauthorizedAccessException if
    // it cannot be read.
    public abstract Task<Stream> OpenRead();

    // The file for a form, or all files below the folder
    public abstract Task<ImmutableArray<HostFile>> CreateHostFiles(CancellationToken cancellationToken);
}
