using System;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Typing;

// Finds out what the editor should change after the user has typed something.
internal sealed class AutomaticFormatter
{
    private const char Space = ' ';
    private const char Hyphen = '-';
    private const string Dash = "—";

    // The characters that can lead to a change: these two, and the punctuation that ends a word
    private const string Triggers = " -.,;:!?)";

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
        // Most characters do not lead to a change, and finding the text of the paragraph is work.
        if (typedText.Length == 0 || !Triggers.Contains(typedText[^1]) || FindText() is not { } text)
        {
            return null;
        }

        // A space between two blocks is not visible.
        if (!text.Characters.EndsWith(typedText[^1]))
        {
            return null;
        }

        var wordEnd = text.Characters.Length - 1;
        return typedText[^1] switch
        {
            Hyphen => FindDash(text),
            Space => FindList(text) ?? FindWordChange(text, wordEnd) ?? FindLink(text, wordEnd),

            // An address can go on after punctuation, so it does not become a link yet.
            _ => FindWordChange(text, wordEnd),
        };
    }

    // The change of the word directly before the caret, or null. The user has pressed the Enter
    // key.
    public EditCommand? FindWordChange()
    {
        return FindText() is { IsAtWordEnd: true } text
            ? FindWordChange(text, text.Characters.Length)
            : null;
    }

    // The horizontal line for the paragraph with the caret, or null. The user has pressed the Enter
    // key.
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

    // The word ends at a number of characters.
    private ContentCommand? FindWordChange(TypedText text, int end)
    {
        return FindFraction(text, end) ?? FindOrdinal(text, end);
    }

    private ContentCommand? FindFraction(TypedText text, int end)
    {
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

    private FormatPlaceCommand? FindOrdinal(TypedText text, int end)
    {
        const int EndingLength = 2;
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
        return LinkUri.Complete(text.Characters[start..end]) is { } uri
            && _session.FindLink(place.Start.Node) is null
            && _session.FindLink(place.End.Node) is null
            ? new FormatPlaceCommand(place, LinkFormat.Instance, uri)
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
