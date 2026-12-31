namespace HyperText.Layout.Placements;

/// <summary>The values of <c>text-decoration-line</c> with a visible line.</summary>
public enum DecorationKind
{
    /// <summary>
    /// A line below the text. In vertical Japanese and Korean text, it is on the right side.
    /// </summary>
    Underline,

    /// <summary>A line above the text.</summary>
    Overline,

    /// <summary>A line through the middle of the text.</summary>
    LineThrough,
}
