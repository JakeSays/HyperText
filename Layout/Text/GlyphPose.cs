namespace HyperText.Layout.Text;

// How the glyphs of a vertical line stand in it. The painter creates such a line like a horizontal
// one, and then turns it.
internal enum GlyphPose : byte
{
    // The glyphs turn together with the line. This is also the value for all horizontal lines.
    Turned,

    // The glyphs stay upright, and each one is below the one before it.
    Upright,

    // Upright glyphs with a slant along the line, because the angle of the style is negative
    UprightSlanted,

    // Glyphs that turn together with the line, but with the slant of the upright ones beside them
    TurnedSlanted,
}
