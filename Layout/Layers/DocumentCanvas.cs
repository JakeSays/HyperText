using HyperText.Css.Colors;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.Layout.Layers;

// What is behind a document, where neither the document nor its elements have a background
internal static class DocumentCanvas
{
    private const uint White = 0xFFFFFFFF;
    private const uint Dark = 0xFF121212;

    // A document with a dark design relies on a dark color. Its styles have to be up to date.
    public static CssColor FindColor(Document document)
    {
        var isDark = document.DocumentElement?.RenderingData is ElementStyle { Style.IsDark: true };
        var color = isDark
            ? Dark
            : White;
        return CssColor.CreateFromBytes(color);
    }
}
