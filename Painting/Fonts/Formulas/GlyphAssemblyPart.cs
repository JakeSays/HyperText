namespace HyperText.Painting.Fonts.Formulas;

// One of the glyphs that a large operator consists of. All sizes are in pixels, along the direction in which the operator grows.
internal readonly struct GlyphAssemblyPart
{
    public ushort Glyph { get; }

    // How far the neighbors can overlap with the start and the end of the glyph
    public float StartConnector { get; }

    public float EndConnector { get; }

    public float Length { get; }

    // Whether the operator can contain the glyph any number of times.
    public bool IsExtender { get; }

    public GlyphAssemblyPart(ushort glyph, float startConnector, float endConnector, float length, bool isExtender)
    {
        Glyph = glyph;
        StartConnector = startConnector;
        EndConnector = endConnector;
        Length = length;
        IsExtender = isExtender;
    }
}
