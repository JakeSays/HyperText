namespace HyperText.Layout.Decorations;

// Where a line below the text is.
internal enum UnderlinePosition
{
    // Just below the baseline
    Baseline,

    // Where the font file defines it
    Font,

    // Below all letters
    Under,

    // On the other side of the text, for Japanese and Korean in vertical lines. The line above the
    // text changes its side too.
    Over,
}
