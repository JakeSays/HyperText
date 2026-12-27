using System;
using Std.Html.Dom;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Formats;
using Std.Html.Editing.Paragraphs;

namespace Std.Html.Editing.Typing;

// Finds out what the editor should change after the user has typed something.
internal sealed class AutomaticFormatter
{
    private const char Space = ' ';
    private const char Hyphen = '-';
    private const string Dash = "—";

    // The fractions that every font contains, and their characters
    private static readonly string[] Fractions = ["1/2", "1/4", "3/4"];
    private static readonly string[] FractionCharacters = ["½", "¼", "¾"];

    private readonly EditSession _session;

    public AutomaticFormatter(EditSession session)
    {
        _session = session;
    }

    // The change after the last typed character, or null
    public EditCommand? FindChange(string typedText)
    {
        if (typedText.Length == 0 || typedText[^1] is not (Space or Hyphen) || FindText() is not { } text)
        {
            return null;
        }

        return typedText[^1] is Hyphen
            ? FindDash(text)
            : FindList(text) ?? FindFraction(text) ?? FindOrdinal(text) ?? FindLink(text, text.Characters.Length - 1);
    }

    // The horizontal line for the paragraph with the caret, or null. The user has pressed the Enter key.
    public EditCommand? FindHorizontalLine()
    {
        const string Hyphens = "---";
        const string DashAndHyphen = "—-";
        return IsActive(AutomaticFormats.HorizontalLines)
            && FindText() is { IsAtEnd: true, Characters: Hyphens or DashAndHyphen } text
            && !IsInList(text)
            ? new TypedLineCommand()
            : null;
    }

    // The link for an address directly before the caret, or null
    public EditCommand? FindLink()
    {
        return FindText() is { IsAtWordEnd: true } text
            ? FindLink(text, text.Characters.Length)
            : null;
    }

    private bool IsActive(AutomaticFormats format)
    {
        return _session.Options.AutomaticFormats.HasFlag(format);
    }

    private bool IsInList(TypedText text)
    {
        return new ListEditor(_session).FindItem(text.Paragraph) is not null;
    }

    // Preformatted text usually is the source of a program, so nothing changes there.
    private TypedText? FindText()
    {
        return TypedText.Create(_session) is { } text && ParagraphStyleCommand.Find(_session, text.Paragraph.Block) is not ParagraphStyle.Preformatted
            ? text
            : null;
    }

    private TypedListCommand? FindList(TypedText text)
    {
        if (!text.IsAtEnd || IsInList(text))
        {
            return null;
        }

        return text.Characters switch
        {
            "* " or "- " when IsActive(AutomaticFormats.BulletedLists) => new TypedListCommand(HtmlTag.Ul),
            "1. " when IsActive(AutomaticFormats.NumberedLists) => new TypedListCommand(HtmlTag.Ol),
            _ => null,
        };
    }

    // A longer row of hyphens is something else, for example a line.
    private ReplaceCommand? FindDash(TypedText text)
    {
        const string Hyphens = "--";
        const string LongRow = "---";
        var end = text.Characters.Length;
        return IsActive(AutomaticFormats.Dashes)
            && text.Characters.EndsWith(Hyphens, StringComparison.Ordinal)
            && !text.Characters.EndsWith(LongRow, StringComparison.Ordinal)
            ? new ReplaceCommand([text.FindPlace(end - Hyphens.Length, end)], Dash, true)
            : null;
    }

    private ContentCommand? FindFraction(TypedText text)
    {
        var end = text.Characters.Length - 1;
        var index = Array.FindIndex(Fractions, fraction => text.Characters.AsSpan(0, end).EndsWith(fraction, StringComparison.Ordinal));
        if (index < 0 || !IsActive(AutomaticFormats.Fractions))
        {
            return null;
        }

        var start = end - Fractions[index].Length;
        var place = text.FindPlace(start, end);
        return IsAtWordStart(text.Characters, start) && _session.FindLink(place.End.Node) is null
            ? new ReplaceCommand([place], FractionCharacters[index], true)
            : null;
    }

    private FormatPlaceCommand? FindOrdinal(TypedText text)
    {
        const int EndingLength = 2;
        var end = text.Characters.Length - 1;
        var digitEnd = end - EndingLength;
        var start = digitEnd;
        while (start > 0 && char.IsAsciiDigit(text.Characters[start - 1]))
        {
            start--;
        }

        if (start >= digitEnd || !IsActive(AutomaticFormats.Ordinals) || !IsAtWordStart(text.Characters, start))
        {
            return null;
        }

        var ending = FindEnding(text.Characters.AsSpan(start, digitEnd - start));
        var place = text.FindPlace(digitEnd, end);
        return text.Characters.AsSpan(digitEnd, EndingLength).Equals(ending, StringComparison.OrdinalIgnoreCase) && _session.FindLink(place.End.Node) is null
            ? new FormatPlaceCommand(place, ScriptFormat.Instance, ScriptFormat.Superscript)
            : null;
    }

    // The word ends at a number of characters.
    private FormatPlaceCommand? FindLink(TypedText text, int length)
    {
        if (!IsActive(AutomaticFormats.Links) || !AddressFinder.Find(text.Characters[..length], out var start, out var end))
        {
            return null;
        }

        var place = text.FindPlace(start, end);
        return LinkAddress.Complete(text.Characters[start..end]) is { } address
            && _session.FindLink(place.Start.Node) is null
            && _session.FindLink(place.End.Node) is null
            ? new FormatPlaceCommand(place, LinkFormat.Instance, address)
            : null;
    }

    // The letters after a number in English
    private static string FindEnding(ReadOnlySpan<char> digits)
    {
        const char TensMark = '1';
        var isTeen = digits.Length > 1 && digits[^2] == TensMark;
        return digits[^1] switch
        {
            '1' when !isTeen => "st",
            '2' when !isTeen => "nd",
            '3' when !isTeen => "rd",
            _ => "th",
        };
    }

    private static bool IsAtWordStart(string characters, int index)
    {
        return index == 0 || char.IsWhiteSpace(characters[index - 1]) || characters[index - 1] is '(' or '[' or '"' or '\'';
    }
}
