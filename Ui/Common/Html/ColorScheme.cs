namespace HyperText.Ui.Common.Html;

/// <summary>
/// The colors that the user prefers. Messages can have a design for each of them.
/// </summary>
public enum ColorScheme
{
    /// <summary>Dark text on a light background.</summary>
    Light,

    /// <summary>
    /// Light text on a dark background. If a message lacks a dark design, it stays light.
    /// </summary>
    Dark,
}
