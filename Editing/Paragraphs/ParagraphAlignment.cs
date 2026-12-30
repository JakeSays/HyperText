namespace HyperText.Editing.Paragraphs;

/// <summary>How the lines of a paragraph are placed between its edges.</summary>
public enum ParagraphAlignment
{
    /// <summary>All lines start at the left edge.</summary>
    Left,

    /// <summary>All lines are in the middle.</summary>
    Center,

    /// <summary>All lines end at the right edge.</summary>
    Right,

    /// <summary>All lines except the last one fill the whole width.</summary>
    Justify,
}
