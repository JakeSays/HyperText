using System.Collections.Immutable;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Tests.Hosting;

// A file that only exists in memory, or a folder if it does not have any content
internal sealed class MemoryFile : TransferFile
{
    private readonly byte[]? _content;

    public override string Name { get; }

    public override bool IsFolder => _content is null;

    public MemoryFile(string name, byte[]? content)
    {
        Name = name;
        _content = content;
    }

    public override Task<Stream> OpenRead()
    {
        return Task.FromResult<Stream>(new MemoryStream(_content!));
    }

    internal override Task<ImmutableArray<HostFile>> CreateHostFiles(CancellationToken cancellationToken)
    {
        return Task.FromResult<ImmutableArray<HostFile>>([new HostFile(Name, "text/plain", _content!)]);
    }
}
