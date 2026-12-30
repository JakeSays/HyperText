using HyperText.Dom;

namespace HyperText.Painting.Fonts.Web;

// Everything that the fonts of a document have in common
internal sealed class WebFontContext
{
    public Document Document { get; }

    public WebFontStore Store { get; }

    public FontLibrary Library { get; }

    public FontPaletteSelector Palettes { get; }

    public FontAlternates Alternates { get; }

    // How many pixels of the screen a CSS pixel has
    public float Zoom { get; }

    public WebFontContext(
        Document document,
        WebFontStore store,
        FontLibrary library,
        FontPaletteSelector palettes,
        FontAlternates alternates,
        float zoom)
    {
        Document = document;
        Store = store;
        Library = library;
        Palettes = palettes;
        Alternates = alternates;
        Zoom = zoom;
    }
}
