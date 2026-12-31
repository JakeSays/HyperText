using System.Drawing;
using System.Globalization;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;

namespace HyperText.Editing.State;

/// <summary>
/// The look of the selected text. If nothing is selected, this is the look of what the user types
/// next.
/// </summary>
public sealed class TextState
{
    private const double PixelsPerPoint = 4.0 / 3;

    /// <summary>Whether the text is bold.</summary>
    public FormatState Bold { get; }

    /// <summary>Whether the text is italic.</summary>
    public FormatState Italic { get; }

    /// <summary>Whether a line is below the text.</summary>
    public FormatState Underline { get; }

    /// <summary>Whether a line goes through the text.</summary>
    public FormatState StrikeThrough { get; }

    /// <summary>Whether the text is above the line.</summary>
    public FormatState Superscript { get; }

    /// <summary>Whether the text is below the line.</summary>
    public FormatState Subscript { get; }

    /// <summary>
    /// The font, or several of them, separated by commas. It is null if the text does not define a
    /// font, so that the reader's own one applies, or if <see cref="HasSeveralFonts" /> is true.
    /// </summary>
    public string? Font { get; }

    /// <summary>Whether parts of the text have different fonts.</summary>
    public bool HasSeveralFonts { get; }

    /// <summary>The size of the font in points, or null if the text has several sizes.</summary>
    public double? Size { get; }

    /// <summary>The color of the text, or null if it has several colors.</summary>
    public Color? Color { get; }

    /// <summary>
    /// The color behind the text, or null if the text does not have one or has several of them.
    /// </summary>
    public Color? Highlight { get; }

    /// <summary>
    /// The URI of the link around the text, or null if the text does not belong to a single link.
    /// </summary>
    public string? Link { get; }

    /// <summary>
    /// The text of the link with the caret, for example for a dialog that changes it. It is null
    /// outside of links, and if something is selected, because <see cref="EditCommands.SetLink" />
    /// changes the selected text then.
    /// </summary>
    public string? LinkText { get; }

    internal TextState(EditSession session)
    {
        var reader = new FormatReader(session);
        Bold = reader.FindState(InheritedFormat.Bold);
        Italic = reader.FindState(InheritedFormat.Italic);
        Underline = reader.FindState(DecorationFormat.Underline);
        StrikeThrough = reader.FindState(DecorationFormat.StrikeThrough);
        Superscript = reader.FindState(ScriptFormat.Instance, ScriptFormat.Superscript);
        Subscript = reader.FindState(ScriptFormat.Instance, ScriptFormat.Subscript);
        Font = reader.FindValue(InheritedFormat.Font, out var hasSeveralFonts);
        HasSeveralFonts = hasSeveralFonts;
        Size = FindPoints(reader.FindValue(InheritedFormat.Size, out _));
        Color = ColorText.Parse(reader.FindValue(InheritedFormat.Color, out _));
        Highlight = ColorText.Parse(reader.FindValue(HighlightFormat.Instance, out _));
        Link = reader.FindValue(LinkFormat.Instance, out _);
        LinkText = session.IsCollapsed
            ? session.FindLink(session.Start.Node)?.TextContent
            : null;
    }

    // The normal form of a size is always in pixels.
    private static double? FindPoints(string? size)
    {
        const string Unit = "px";
        const int Digits = 1;
        return size is not null && double.TryParse(size.Replace(Unit, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var pixels)
            ? double.Round(pixels / PixelsPerPoint, Digits)
            : null;
    }
}
