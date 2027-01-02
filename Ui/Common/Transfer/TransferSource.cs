using System.Collections.Immutable;
using System.Threading.Tasks;

namespace HyperText.Ui.Common.Transfer;

/// <summary>
/// The clipboard, or something that the user drags over the control. The other program can have the
/// content in several forms, and only the necessary ones should be read.
/// </summary>
public abstract class TransferSource
{
    /// <summary>
    /// The files and folders, or an empty list. Nothing has been read from them yet.
    /// </summary>
    public abstract ImmutableArray<TransferFile> Files { get; }

    internal TransferSource()
    {
    }

    /// <summary>Checks whether the content exists in a form. This does not read it.</summary>
    /// <param name="format">The form.</param>
    /// <returns>True if the other program offers this form.</returns>
    public abstract bool Contains(TransferFormat format);

    /// <summary>Reads the HTML.</summary>
    /// <param name="maximumSize">The limit in bytes.</param>
    /// <returns>
    /// The markup, which can be a whole document or only a part of one, or null if it is missing or
    /// larger than the limit.
    /// </returns>
    public abstract Task<string?> ReadMarkup(int maximumSize);

    /// <summary>Reads a picture that consists of pixels.</summary>
    /// <returns>The content of an image file, or null if the picture is missing.</returns>
    public abstract Task<byte[]?> ReadPicture();

    /// <summary>Reads the plain text.</summary>
    /// <returns>The text, or null if it is missing.</returns>
    public abstract Task<string?> ReadText();
}
