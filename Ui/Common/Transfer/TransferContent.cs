namespace HyperText.Ui.Common.Transfer;

// Content of a document for the clipboard, or for another place that the user drags it to
internal sealed class TransferContent
{
    public string Text { get; }

    // The content of an HTML body, or null. The control adds everything that the operating system
    // needs around it.
    public string? Markup { get; }

    // If the content only consists of a picture, this is its file, usually a PNG file. Programs for
    // pictures do not understand HTML.
    public byte[]? Picture { get; }

    public TransferContent(string text, string? markup = null, byte[]? picture = null)
    {
        Text = text;
        Markup = markup;
        Picture = picture;
    }
}
