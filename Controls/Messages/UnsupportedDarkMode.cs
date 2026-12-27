namespace Std.Html.Controls.Messages;

/// <summary>What a dark application does with messages that do not have a design for dark colors.</summary>
public enum UnsupportedDarkMode
{
    /// <summary>The message appears on white, with its own colors.</summary>
    ShowAsDesigned,

    /// <summary>
    /// Light backgrounds become dark, and dark text and lines become light. Pictures stay as they are. This only changes what the control
    /// displays, and neither the message nor copied content.
    /// </summary>
    Recolor,
}
