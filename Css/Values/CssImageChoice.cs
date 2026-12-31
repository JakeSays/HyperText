using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// One of the images in "image-set()", such as "url(large.png) 2x".
internal sealed class CssImageChoice
{
    public CssValue Image { get; }

    // The number of pixels in the image for each pixel of the page.
    public CssValue Resolution { get; }

    // The format of the image, such as "image/png". A browser ignores images with a format that it
    // does not support.
    public string? MimeType { get; }

    public CssImageChoice(CssValue image, CssValue resolution, string? mimeType)
    {
        Image = image;
        Resolution = resolution;
        MimeType = mimeType;
    }

    public void AppendTo(StringBuilder output)
    {
        Image.AppendTo(output);
        output.Append(' ');
        Resolution.AppendTo(output);
        if (MimeType is not null)
        {
            output.Append(" type(");
            CssTextFormat.AppendString(output, MimeType);
            output.Append(')');
        }
    }
}
