using HyperText.Dom;
using HyperText.Style.Environment;

namespace HyperText.Layout.Text;

/// <summary>
/// The fonts for a <see cref="LayoutEngine" />. The class <c>FontCollection</c> in the library
/// <c>HyperText.Fonts</c> implements it.
/// </summary>
/// <remarks>
/// An application cannot derive its own class, because the contract between the layout and the
/// fonts changes with the layout. It can add its own files to a <c>FontCollection</c> instead.
/// </remarks>
public abstract class FontSource
{
    internal FontSource()
    {
    }

    // Creates the fonts of one document. The environment does not contain a measurer yet. The
    // family is that of text whose font the document does not define.
    internal abstract DocumentFonts CreateFonts(Document document, StyleEnvironment environment, string defaultFamily, LayoutLimits limits);
}
