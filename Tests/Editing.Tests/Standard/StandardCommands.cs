using System;
using System.Drawing;
using System.Globalization;
using HyperText.Editing.Commands;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Tests.Standard;

// Finds our commands for the standard ones. See https://w3c.github.io/editing/docs/execCommand/.
internal static class StandardCommands
{
    // Whether a command only changes how later ones create their markup. This does not matter for
    // us.
    public static bool IsSetting(string name)
    {
        return name.ToLowerInvariant() is "stylewithcss" or "usecss" or "defaultparagraphseparator";
    }

    // The result is null if we do not have such a command.
    public static EditCommand? Find(string name, string value)
    {
        return name.ToLowerInvariant() switch
        {
            "bold" => EditCommands.ToggleBold,
            "italic" => EditCommands.ToggleItalic,
            "underline" => EditCommands.ToggleUnderline,
            "strikethrough" => EditCommands.ToggleStrikeThrough,
            "superscript" => EditCommands.ToggleSuperscript,
            "subscript" => EditCommands.ToggleSubscript,
            "removeformat" => EditCommands.ClearFormat,
            "delete" => EditCommands.DeleteBackward,
            "forwarddelete" => EditCommands.DeleteForward,
            "insertparagraph" => EditCommands.InsertParagraph,
            "insertlinebreak" => EditCommands.InsertLineBreak,
            "insertorderedlist" => EditCommands.ToggleNumberedList,
            "insertunorderedlist" => EditCommands.ToggleBulletedList,
            "indent" => EditCommands.Indent,
            "outdent" => EditCommands.Outdent,
            "justifyleft" => EditCommands.SetAlignment(ParagraphAlignment.Left),
            "justifycenter" => EditCommands.SetAlignment(ParagraphAlignment.Center),
            "justifyright" => EditCommands.SetAlignment(ParagraphAlignment.Right),
            "justifyfull" => EditCommands.SetAlignment(ParagraphAlignment.Justify),
            "inserthorizontalrule" => EditCommands.InsertHorizontalLine,
            "inserthtml" => new InsertContentCommand(value),
            "unlink" => EditCommands.RemoveLink,
            "createlink" when EditCommands.IsLinkUri(value) => EditCommands.SetLink(value),
            "inserttext" when value.Length > 0 => EditCommands.InsertText(value),
            "fontname" when value.Length > 0 => EditCommands.SetFont(value),
            "fontsize" when FindSize(value) is { } size => EditCommands.SetFontSize(size),
            "forecolor" when FindColor(value) is { } color => EditCommands.SetTextColor(color),
            "backcolor" or "hilitecolor" when FindColor(value) is { } color => EditCommands.SetHighlight(color),
            "formatblock" when FindStyle(value) is { } style => EditCommands.SetParagraphStyle(style),
            _ => null,
        };
    }

    // The sizes of the old attribute "size" in points
    private static double? FindSize(string value)
    {
        return value switch
        {
            "1" => 7.5,
            "2" => 9.75,
            "3" => 12,
            "4" => 13.5,
            "5" => 18,
            "6" => 24,
            "7" => 36,
            _ => null,
        };
    }

    private static Color? FindColor(string value)
    {
        const int HexadecimalLength = 7;
        return value.Length == HexadecimalLength
            && value[0] == '#'
            && int.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var number)
                ? Color.FromArgb(byte.MaxValue, Color.FromArgb(number))
                : null;
    }

    private static ParagraphStyle? FindStyle(string value)
    {
        return value.Trim('<', '>').ToLowerInvariant() switch
        {
            "p" or "div" => ParagraphStyle.Normal,
            "h1" => ParagraphStyle.Heading1,
            "h2" => ParagraphStyle.Heading2,
            "h3" => ParagraphStyle.Heading3,
            "h4" => ParagraphStyle.Heading4,
            "h5" => ParagraphStyle.Heading5,
            "h6" => ParagraphStyle.Heading6,
            "pre" => ParagraphStyle.Preformatted,
            _ => null,
        };
    }
}
