namespace HyperText.Painting.Fonts.Files;

// The outlines of all glyphs from a file in the format "WOFF2"
internal sealed class PackedOutlines
{
    // The table "glyf"
    public byte[] Outlines { get; }

    // The table "loca"
    public byte[] Places { get; }

    // The left edge of each glyph. Combined glyphs have a 0 here.
    public short[] Lefts { get; }

    public PackedOutlines(byte[] outlines, byte[] places, short[] lefts)
    {
        Outlines = outlines;
        Places = places;
        Lefts = lefts;
    }
}
