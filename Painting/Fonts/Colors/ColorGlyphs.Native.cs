using System.Runtime.InteropServices;

namespace HyperText.Painting.Fonts.Colors;

// The functions of HarfBuzz that tell whether a glyph has colors
internal sealed partial class ColorGlyphs
{
    private const string LibraryName = "libHarfBuzzSharp";

    [LibraryImport(LibraryName)]
    private static partial int hb_ot_color_glyph_has_paint(nint face, uint glyph);

    [LibraryImport(LibraryName)]
    private static partial uint hb_ot_color_glyph_get_layers(nint face, uint glyph, uint start, nint count, nint layers);
}
