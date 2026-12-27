namespace Std.Html.Controls.Messages;

/// <summary>Whether a control displays all of a message.</summary>
public enum LoadOutcome
{
    /// <summary>The control displays everything.</summary>
    Complete,

    /// <summary>The message exceeds one of the limits, and the rest of it is missing.</summary>
    Incomplete,

    /// <summary>The preparation lasted too long, so the control is empty.</summary>
    TimedOut,

    /// <summary>The host loaded another message before this one was ready.</summary>
    Canceled,
}
