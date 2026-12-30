namespace HyperText.Painting.Svg;

// What the attributes of an SVG text define for one character. A missing value is null.
internal struct SvgTextCharacter
{
    public float? X { get; set; }

    public float? Y { get; set; }

    // The distance from the usual place
    public float? OffsetX { get; set; }

    public float? OffsetY { get; set; }

    public float? Rotation { get; set; }

    // Whether the alignment of the text starts again here.
    public bool StartsChunk { get; set; }

    // Whether the character has to be separate from those before it.
    public readonly bool HasOwnPlace => X is not null || Y is not null || OffsetX is not null || OffsetY is not null || Rotation is not null;
}
