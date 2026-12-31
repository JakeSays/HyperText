namespace HyperText.Fonts;

// How the characters stand in their line.
internal enum TextOrientation : byte
{
    // The characters are beside each other. The whole line can be turned, but this does not have an
    // influence on its glyphs.
    Horizontal,

    // Chinese, Japanese and Korean characters are upright in a vertical line, and all others are
    // turned.
    Mixed,

    // All characters are upright in a vertical line.
    Upright,
}
