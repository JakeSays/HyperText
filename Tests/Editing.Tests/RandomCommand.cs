using System.Collections.Immutable;
using System.Drawing;
using HyperText.Editing.Commands;
using HyperText.Editing.Email;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Tests;

// A command for random editing, and what it is allowed to change.
internal sealed class RandomCommand
{
    // A horizontal line counts as one character.
    private const string Line = "\uFFFC";
    private const string On = "on";
    private const string Red = "rgb(255, 0, 0)";
    private const string Yellow = "rgb(255, 255, 0)";

    public static readonly ImmutableArray<RandomCommand> All =
    [
        new("text", EditCommands.InsertText("x"), "x"),
        new("space", EditCommands.InsertText(" "), ""),
        new("lines", EditCommands.InsertText("1\n2"), "12"),
        new("paste inline", new InsertContentCommand("<b>1</b> <a href=\"x\">2</a>"), "12"),
        new("paste paragraphs", new InsertContentCommand("<p>1</p>\n<p style=\"color: blue\">2</p>\n<h2>3</h2>"), "123"),
        new("paste list", new InsertContentCommand("<ul><li>1</li><li>2<ol><li>3</li></ol></li></ul>"), "123"),
        new("paste table", new InsertContentCommand("1<table><tbody><tr><td>2</td><td>3</td></tr></tbody></table>4"), "1234"),


        // Preformatted text cannot contain the line.
        new("paste line", new InsertContentCommand("<hr>"), null),
        new("paragraph", EditCommands.InsertParagraph, ""),
        new("break", EditCommands.InsertLineBreak, ""),
        new("backward", EditCommands.DeleteBackward, ""),
        new("forward", EditCommands.DeleteForward, ""),
        new("word backward", EditCommands.DeleteWordBackward, ""),
        new("word forward", EditCommands.DeleteWordForward, ""),
        new("bold", EditCommands.ToggleBold, InheritedFormat.Bold, On, true),
        new("italic", EditCommands.ToggleItalic, InheritedFormat.Italic, On, true),
        new("underline", EditCommands.ToggleUnderline, DecorationFormat.Underline, On, true),
        new("strike", EditCommands.ToggleStrikeThrough, DecorationFormat.StrikeThrough, On, true),
        new("superscript", EditCommands.ToggleSuperscript, ScriptFormat.Instance, ScriptFormat.Superscript, true, InheritedFormat.Size),
        new("font", EditCommands.SetFont("Arial"), InheritedFormat.Font, "Arial", false, InheritedFormat.Size),
        new("size", EditCommands.SetFontSize(12), InheritedFormat.Size, "16px", false),
        new("color", EditCommands.SetTextColor(Color.Red), InheritedFormat.Color, Red, false),
        new("highlight", EditCommands.SetHighlight(Color.Yellow), HighlightFormat.Instance, Yellow, false),

        // If nothing is selected, these commands change the whole link with the caret, or insert a
        // new one.
        new("link", EditCommands.SetLink("https://a.example/"), null),
        new("link text", EditCommands.SetLink("https://a.example/", "12"), null),
        new("no link", EditCommands.RemoveLink, false),
        new("line", EditCommands.InsertHorizontalLine, Line),
        new("table", EditCommands.InsertTable(2, 2), ""),
        new("row above", EditCommands.InsertRowAbove, true),
        new("row below", EditCommands.InsertRowBelow, true),
        new("column before", EditCommands.InsertColumnBefore, true),
        new("column after", EditCommands.InsertColumnAfter, true),
        new("merge cells", EditCommands.MergeCells),
        new("unmerge cells", EditCommands.UnmergeCells, true),
        new("split cells", EditCommands.SplitCells(2, 2), true),
        new("no rows", EditCommands.DeleteRows, null),
        new("no columns", EditCommands.DeleteColumns, null),
        new("no table", EditCommands.DeleteTable, null),
        new("next cell", EditCommands.SelectNextCell, true),
        new("previous cell", EditCommands.SelectPreviousCell, true),
        new("cell color", EditCommands.SetCellBackground(Color.Yellow), true),
        new("cell border", EditCommands.SetCellBorder(Color.Red), true),
        new("table border", EditCommands.SetTableBorder(null), true),
        new("signature", new SetSignatureCommand("<b>1</b>"), null),
        new("no signature", new SetSignatureCommand(""), null),
        new("clear", EditCommands.ClearFormat, false),
        new("bullets", EditCommands.ToggleBulletedList, true),
        new("numbers", EditCommands.ToggleNumberedList, true),
        new("letters", EditCommands.SetListMarkers(ListMarkerStyle.SmallLetters), true),
        new("squares", EditCommands.SetListMarkers(ListMarkerStyle.Square), true),
        new("first number", EditCommands.SetListStart(5), true),
        new("quote", EditCommands.ToggleQuote, true),
        // An item can move into another one with formats of its own.
        new("indent", EditCommands.Indent, false),
        new("outdent", EditCommands.Outdent, false),
        new("center", EditCommands.SetAlignment(ParagraphAlignment.Center), true),
        new("left", EditCommands.SetAlignment(ParagraphAlignment.Left), true),
        new("line height", EditCommands.SetLineHeight(1.5), true),
        new("normal line height", EditCommands.SetLineHeight(null), true),
        new("right to left", EditCommands.SetDirection(WritingDirection.RightToLeft), true),
        new("left to right", EditCommands.SetDirection(WritingDirection.LeftToRight), true),
        new("heading", EditCommands.SetParagraphStyle(ParagraphStyle.Heading1), false),
        new("normal", EditCommands.SetParagraphStyle(ParagraphStyle.Normal), false),
        new("preformatted", EditCommands.SetParagraphStyle(ParagraphStyle.Preformatted), false),
    ];

    public string Label { get; }

    public EditCommand Command { get; }

    // The format that the command sets for the selected text, or null
    public CharacterFormat? Format { get; }

    public string? Value { get; }

    // Whether the command removes the format if the whole selection has it.
    public bool IsToggle { get; }

    // The text that replaces the selection, apart from its spaces, or null if the test does not
    // check this
    public string? Replacement { get; }

    // Whether the text stays the same.
    public bool KeepsText { get; }

    // Whether the text can have another order, but stays the same otherwise.
    public bool MovesText { get; }

    // The formats that can change anywhere
    public ImmutableArray<CharacterFormat> IgnoredFormats { get; }

    private RandomCommand(string label, EditCommand command)
    {
        Label = label;
        Command = command;
        MovesText = true;
    }

    private RandomCommand(string label, EditCommand command, string? replacement)
    {
        Label = label;
        Command = command;
        Replacement = replacement;
        IgnoredFormats = CharacterFormats.All;
    }

    private RandomCommand(string label, EditCommand command, bool keepsFormats)
    {
        Label = label;
        Command = command;
        KeepsText = true;
        IgnoredFormats = keepsFormats
            ? []
            : CharacterFormats.All;
    }

    private RandomCommand(string label, EditCommand command, CharacterFormat format, string value, bool isToggle, CharacterFormat? ignoredFormat = null)
    {
        Label = label;
        Command = command;
        Format = format;
        Value = value;
        IsToggle = isToggle;
        KeepsText = true;
        IgnoredFormats = ignoredFormat is null
            ? []
            : [ignoredFormat];
    }
}
