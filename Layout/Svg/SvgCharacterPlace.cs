namespace HyperText.Layout.Svg;

// The place of a character during the layout of an SVG text. The names follow the standard "SVG 2".
internal sealed class SvgCharacterPlace
{
    // The fragment that contains the character
    public int FragmentIndex { get; }

    // Whether the character belongs to the letter before it, for example as a part of a ligature.
    public bool IsMiddle { get; }

    public bool StartsChunk { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    // The place before the attributes change it
    public float UsualX { get; }

    public float UsualY { get; }

    // The size along the line. A character in the middle of a letter does not have any.
    public float InlineSize { get; set; }

    public float? Rotation { get; set; }

    public float LengthScale { get; set; } = 1;

    // How far the attribute "textLength" has moved the character
    public float LengthShiftX { get; set; }

    public float LengthShiftY { get; set; }

    // Whether the attribute "textLength" of an element inside of the current one applies to the
    // character.
    public bool HasLength { get; set; }

    public bool IsOnPath { get; set; }

    public bool IsHidden { get; set; }

    public float PathDistance { get; set; }

    public SvgCharacterPlace(int fragmentIndex, bool isMiddle, float usualX, float usualY, float inlineSize)
    {
        FragmentIndex = fragmentIndex;
        IsMiddle = isMiddle;
        UsualX = usualX;
        UsualY = usualY;
        InlineSize = inlineSize;
    }
}
