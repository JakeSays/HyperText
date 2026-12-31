namespace HyperText.Editing.Paragraphs;

/// <summary>The kind of a paragraph.</summary>
public enum ParagraphStyle
{
    /// <summary>Normal text.</summary>
    Normal,

    /// <summary>The heading of the first level, which is usually the largest one.</summary>
    Heading1,

    /// <summary>A heading of the second level.</summary>
    Heading2,

    /// <summary>A heading of the third level.</summary>
    Heading3,

    /// <summary>A heading of the fourth level.</summary>
    Heading4,

    /// <summary>A heading of the fifth level.</summary>
    Heading5,

    /// <summary>A heading of the sixth level.</summary>
    Heading6,

    /// <summary>
    /// Text in a font with a fixed width that keeps all of its spaces, for example source code.
    /// </summary>
    Preformatted,
}
