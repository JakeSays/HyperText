namespace HyperText.Editing.Cleaning;

/// <summary>What pasted content keeps of its look.</summary>
public enum PasteMode
{
    /// <summary>Fonts, colors, spaces and borders, but not the layout of a web page.</summary>
    KeepFormatting,

    /// <summary>
    /// Bold and italic text, links, lists, headings, tables and images. The font, its size and its color are those of the text at the
    /// caret.
    /// </summary>
    MatchDestination,

    /// <summary>Only the text.</summary>
    PlainText,
}
