using System;
using System.Globalization;
using HyperText.Css.Properties;

namespace HyperText.Ui.Common.Accessibility;

/// <summary>
/// The words that a screen reader speaks in addition to the content of the message. They are in
/// English unless the host changes them.
/// </summary>
public sealed class SpokenLabels
{
    /// <summary>
    /// The name of the control if it does not have another one, and the message does not have a
    /// title.
    /// </summary>
    public string Message { get; set; } = "Message";

    /// <summary>The kind of element for a part of another message.</summary>
    public string Quote { get; set; } = "quote";

    /// <summary>The kind of element for a row of a table.</summary>
    public string Row { get; set; } = "row";

    /// <summary>
    /// The name of a button that scrolls up, unless the message contains another one.
    /// </summary>
    public string ScrollUp { get; set; } = "Scroll up";

    /// <summary>
    /// The name of a button that scrolls to the right, unless the message contains another one.
    /// </summary>
    public string ScrollRight { get; set; } = "Scroll right";

    /// <summary>
    /// The name of a button that scrolls down, unless the message contains another one.
    /// </summary>
    public string ScrollDown { get; set; } = "Scroll down";

    /// <summary>
    /// The name of a button that scrolls to the left, unless the message contains another one.
    /// </summary>
    public string ScrollLeft { get; set; } = "Scroll left";

    /// <summary>The caret is in an empty line.</summary>
    public string Blank { get; set; } = "blank";

    /// <summary>The caret is before a space.</summary>
    public string Space { get; set; } = "space";

    /// <summary>The user selected more text. The place for the text is <c>{0}</c>.</summary>
    public string Selected { get; set; } = "{0} selected";

    /// <summary>The user selected less text. The place for the text is <c>{0}</c>.</summary>
    public string NotSelected { get; set; } = "{0} not selected";

    /// <summary>The user switched a format on. The place for its name is <c>{0}</c>.</summary>
    public string SwitchedOn { get; set; } = "{0} on";

    /// <summary>The user switched a format off. The place for its name is <c>{0}</c>.</summary>
    public string SwitchedOff { get; set; } = "{0} off";

    /// <summary>The name of the format for bold text.</summary>
    public string Bold { get; set; } = "Bold";

    /// <summary>The name of the format for italic text.</summary>
    public string Italic { get; set; } = "Italic";

    /// <summary>The name of the format for underlined text.</summary>
    public string Underline { get; set; } = "Underline";

    /// <summary>The name of the format for text with a line through it.</summary>
    public string StrikeThrough { get; set; } = "Strikethrough";

    /// <summary>The name of the format for lists with bullets.</summary>
    public string BulletedList { get; set; } = "Bulleted list";

    /// <summary>The name of the format for lists with numbers.</summary>
    public string NumberedList { get; set; } = "Numbered list";

    internal string GetScrollName(CssLogicalSide side)
    {
        return side switch
        {
            CssLogicalSide.Top => ScrollUp,
            CssLogicalSide.Right => ScrollRight,
            CssLogicalSide.Bottom => ScrollDown,
            CssLogicalSide.Left => ScrollLeft,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "This is not a side of the screen."),
        };
    }

    internal static string Insert(string text, string content)
    {
        return string.Format(CultureInfo.CurrentCulture, text, content);
    }
}
