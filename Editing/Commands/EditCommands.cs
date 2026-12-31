using System;
using System.Drawing;
using System.Globalization;
using HyperText.Dom;
using HyperText.Editing.Formats;
using HyperText.Editing.History;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.Typing;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Commands;

/// <summary>
/// Creates the commands for messages. If nothing is selected, a command for the look of characters
/// applies to the text that the user types next.
/// </summary>
public static partial class EditCommands
{
    private const string On = "on";

    /// <summary>Reverses the last command.</summary>
    public static EditCommand Undo { get; } = new HistoryCommand(false);

    /// <summary>Repeats the last command that was reversed.</summary>
    public static EditCommand Redo { get; } = new HistoryCommand(true);

    /// <summary>Starts a new paragraph, as the Enter key does.</summary>
    public static EditCommand InsertParagraph { get; } = new InsertLineCommand(true);

    /// <summary>Starts a new line in the same paragraph.</summary>
    public static EditCommand InsertLineBreak { get; } = new InsertLineCommand(false);

    /// <summary>Deletes the selection or the character before the caret.</summary>
    public static EditCommand DeleteBackward { get; } = new DeleteCommand(false, TextUnit.Letter);

    /// <summary>Deletes the selection or the character after the caret.</summary>
    public static EditCommand DeleteForward { get; } = new DeleteCommand(true, TextUnit.Letter);

    /// <summary>
    /// Deletes the selection, or everything from the start of the word to the caret.
    /// </summary>
    public static EditCommand DeleteWordBackward { get; } = new DeleteCommand(false, TextUnit.Word);

    /// <summary>
    /// Deletes the selection, or everything from the caret to the end of the word.
    /// </summary>
    public static EditCommand DeleteWordForward { get; } = new DeleteCommand(true, TextUnit.Word);

    /// <summary>Makes the text bold, or normal if it already is.</summary>
    public static EditCommand ToggleBold { get; } = new FormatCommand(InheritedFormat.Bold, On, true);

    /// <summary>Makes the text italic, or normal if it already is.</summary>
    public static EditCommand ToggleItalic { get; } = new FormatCommand(InheritedFormat.Italic, On, true);

    /// <summary>Underlines the text, or removes the line.</summary>
    public static EditCommand ToggleUnderline { get; } = new FormatCommand(DecorationFormat.Underline, On, true);

    /// <summary>Draws a line through the text, or removes it.</summary>
    public static EditCommand ToggleStrikeThrough { get; } = new FormatCommand(DecorationFormat.StrikeThrough, On, true);

    /// <summary>Makes the text small and moves it up, or reverses this.</summary>
    public static EditCommand ToggleSuperscript { get; } = new FormatCommand(ScriptFormat.Instance, ScriptFormat.Superscript, true);

    /// <summary>Makes the text small and moves it down, or reverses this.</summary>
    public static EditCommand ToggleSubscript { get; } = new FormatCommand(ScriptFormat.Instance, ScriptFormat.Subscript, true);

    /// <summary>Removes all formats of the text.</summary>
    public static EditCommand ClearFormat { get; } = new ClearFormatCommand();

    /// <summary>
    /// Turns the paragraphs into a list with bullets, or back into normal paragraphs.
    /// </summary>
    public static EditCommand ToggleBulletedList { get; } = new ListCommand(HtmlTag.Ul);

    /// <summary>
    /// Turns the paragraphs into a list with numbers, or back into normal paragraphs.
    /// </summary>
    public static EditCommand ToggleNumberedList { get; } = new ListCommand(HtmlTag.Ol);

    /// <summary>Puts the paragraphs into a quote, or moves them out of it.</summary>
    public static EditCommand ToggleQuote { get; } = new QuoteCommand();

    /// <summary>
    /// Moves the paragraphs away from the edge, or items of a list one level down.
    /// </summary>
    public static EditCommand Indent { get; } = new IndentCommand(false);

    /// <summary>Moves the paragraphs back to the edge, or items of a list one level up.</summary>
    public static EditCommand Outdent { get; } = new IndentCommand(true);

    /// <summary>
    /// Turns links into normal text. If nothing is selected, this is the link with the caret.
    /// </summary>
    public static EditCommand RemoveLink { get; } = new LinkCommand(null, null);

    /// <summary>Replaces the selection by a horizontal line.</summary>
    public static EditCommand InsertHorizontalLine { get; } = new InsertHorizontalLineCommand();

    /// <summary>Whether <see cref="SetLink" /> allows a URI.</summary>
    /// <param name="uri">The URI that the user has typed.</param>
    /// <returns>False if the URI is empty or a script.</returns>
    public static bool IsLinkUri(string uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return LinkUri.Complete(uri) is not null;
    }

    /// <summary>
    /// Turns the selected text into a link. If nothing is selected, the command changes the link
    /// with the caret, or inserts a new one.
    /// </summary>
    /// <param name="uri">
    /// The URI. If it lacks a protocol, it gets <c>mailto:</c> or <c>https://</c>. Scripts are not
    /// allowed.
    /// </param>
    /// <param name="text">
    /// The text of the link, or null to keep the old one. A new link displays its URI then.
    /// </param>
    /// <returns>The command.</returns>
    public static EditCommand SetLink(string uri, string? text = null)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return LinkUri.Complete(uri) is { } usedUri
            ? new LinkCommand(usedUri, text)
            : throw new ArgumentException("The URI is empty or a script.", nameof(uri));
    }

    /// <summary>Replaces the selection by a text.</summary>
    /// <param name="text">The text. Each line break in it starts a new paragraph.</param>
    /// <returns>The command.</returns>
    public static EditCommand InsertText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new InsertTextCommand(text, EditStepKind.Command);
    }

    /// <summary>
    /// Replaces the last characters before the caret, for example <c>:smile</c> by an emoji. The
    /// new text looks like the first one of these characters. The command cannot run if something
    /// is selected, or if the paragraph has fewer characters before the caret.
    /// </summary>
    /// <param name="length">The number of characters to replace.</param>
    /// <param name="text">The new text. Line breaks in it become spaces.</param>
    /// <returns>The command.</returns>
    public static EditCommand ReplaceBeforeCaret(int length, string text)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        ArgumentNullException.ThrowIfNull(text);
        return new ReplaceBeforeCaretCommand(length, text);
    }

    /// <summary>Changes the font.</summary>
    /// <param name="family">
    /// The font, or several of them, separated by commas. The first one that the computer of the
    /// reader has is used.
    /// </param>
    /// <returns>The command.</returns>
    public static EditCommand SetFont(string family)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(family);
        return new FormatCommand(InheritedFormat.Font, family, false);
    }

    /// <summary>Changes the size of the font.</summary>
    /// <param name="points">The size in points.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetFontSize(double points)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(points);
        return new FormatCommand(InheritedFormat.Size, points.ToString(CultureInfo.InvariantCulture) + "pt", false);
    }

    /// <summary>Changes the color of the text.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetTextColor(Color color)
    {
        return new FormatCommand(InheritedFormat.Color, ColorText.Format(color), false);
    }

    /// <summary>Changes the color behind the text.</summary>
    /// <param name="color">The color, or <see langword="null"/> to remove it.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetHighlight(Color? color)
    {
        var value = color is { } usedColor
            ? ColorText.Format(usedColor)
            : null;
        return new FormatCommand(HighlightFormat.Instance, value, false);
    }

    /// <summary>Changes how the lines of the paragraphs are placed.</summary>
    /// <param name="alignment">The place of the lines.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetAlignment(ParagraphAlignment alignment)
    {
        return new AlignCommand(alignment);
    }

    /// <summary>Changes the distance of the lines in the paragraphs.</summary>
    /// <param name="factor">
    /// A multiple of the font size such as 1.5, or null if the font decides.
    /// </param>
    /// <returns>The command.</returns>
    public static EditCommand SetLineHeight(double? factor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(factor ?? 1, nameof(factor));
        return new LineHeightCommand(factor);
    }

    /// <summary>
    /// Changes the side where the lines of the paragraphs start. In a list, this applies to all
    /// items.
    /// </summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetDirection(WritingDirection direction)
    {
        return new DirectionCommand(direction);
    }

    /// <summary>Changes the kind of the paragraphs, for example to a heading.</summary>
    /// <param name="style">The kind.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetParagraphStyle(ParagraphStyle style)
    {
        return new ParagraphStyleCommand(style);
    }

    /// <summary>
    /// Chooses the bullets or numbers of the lists that contain the selected paragraphs. Paragraphs
    /// outside of a list become a new one.
    /// </summary>
    /// <param name="style">The bullets or numbers.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetListMarkers(ListMarkerStyle style)
    {
        return new ListMarkerCommand(style);
    }

    /// <summary>
    /// Changes the first number of the list with the caret, for example to continue an earlier
    /// list. This is only possible in a list with numbers.
    /// </summary>
    /// <param name="number">The number of the first item.</param>
    /// <returns>The command.</returns>
    public static EditCommand SetListStart(int number)
    {
        return new ListStartCommand(number);
    }
}
