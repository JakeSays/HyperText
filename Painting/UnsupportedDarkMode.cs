namespace HyperText.Painting;

/// <summary>
/// What a dark application does with documents that do not have a design for dark colors.
/// </summary>
public enum UnsupportedDarkMode
{
    /// <summary>The document appears on white, with its own colors.</summary>
    ShowAsDesigned,

    /// <summary>
    /// Light backgrounds become dark, and dark text and lines become light. Pictures stay as they
    /// are. This only changes what the user sees, and neither the document nor copied content.
    /// </summary>
    Recolor,
}
