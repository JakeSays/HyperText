using System.Collections.Immutable;
using System.Threading.Tasks;

namespace HyperText.Ui.Common.Transfer;

// The clipboard, or something that the user drags over the control. The other program can have the
// content in several forms, and only the necessary ones should be read.
internal abstract class TransferSource
{
    // The files and folders, or an empty list. Nothing has been read from them yet.
    public abstract ImmutableArray<TransferFile> Files { get; }

    public abstract bool Contains(TransferFormat format);

    // The HTML text, or null if it is missing or longer than the limit in bytes
    public abstract Task<string?> ReadMarkup(int maximumSize);

    // The file of a picture that consists of pixels, or null
    public abstract Task<byte[]?> ReadPicture();

    public abstract Task<string?> ReadText();
}
