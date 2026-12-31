using System;
using HyperText.Layout.Text;

namespace HyperText.Fonts;

// Finds the parts of a text that are colorful pictures. A picture can consist of several
// characters, and some characters are only pictures together with others. The rules are those of
// Unicode Technical Standard 51, as Chromium applies them.
internal static class EmojiScanner
{
    private const int ZeroWidthJoiner = 0x200D;
    private const int EnclosingBackslash = 0x20E0;
    private const int EnclosingKeycap = 0x20E3;
    private const int TextSelector = 0xFE0E;
    private const int PictureSelector = 0xFE0F;
    private const int BlackFlag = 0x1F3F4;
    private const int FirstRegionalIndicator = 0x1F1E6;
    private const int LastRegionalIndicator = 0x1F1FF;
    private const int FirstSkinTone = 0x1F3FB;
    private const int LastSkinTone = 0x1F3FF;
    private const int FirstTag = 0xE0020;
    private const int LastTag = 0xE007E;
    private const int EndTag = 0xE007F;

    // The characters that are pictures even if a selector is missing
    private static readonly Lazy<CharacterRanges> Pictures = Load("Emoji.txt");

    // The characters that can be pictures. Some of them, such as digits, are usually text.
    private static readonly Lazy<CharacterRanges> Symbols = Load("EmojiSymbols.txt");

    // Hands and people, which can have a skin tone. These are always pictures, unless a selector
    // turns them into text.
    private static readonly Lazy<CharacterRanges> People = Load("EmojiPeople.txt");

    // Whether a character can be a picture. This also includes digits.
    public static bool IsEmoji(int character)
    {
        return Symbols.Value.Contains(character);
    }

    // Whether a character is a picture if the text does not contain a selector.
    public static bool IsPicture(int character)
    {
        return Pictures.Value.Contains(character);
    }

    // The end of the picture that starts at the index, or the index itself if the next character is
    // normal text.
    public static int FindEnd(string text, int index, int end)
    {
        var character = GetCharacter(text, index, end);
        var next = index + GetLength(character);
        if (IsRegionalIndicator(character))
        {
            // Two of these letters are the flag of a country.
            return next < end && IsRegionalIndicator(GetCharacter(text, next, end))
                ? next + GetLength(LastRegionalIndicator)
                : index;
        }

        if (!IsSymbol(character))
        {
            return index;
        }

        if (character == BlackFlag && FindFlagEnd(text, next, end) is { } flagEnd)
        {
            return flagEnd;
        }

        var following = GetCharacter(text, next, end);
        if (following == TextSelector)
        {
            return index;
        }

        if (following == EnclosingBackslash)
        {
            return next + 1;
        }

        var elementEnd = FindElementEnd(text, index, end);
        if (character <= '9' && following == PictureSelector && GetCharacter(text, elementEnd, end) == EnclosingKeycap)
        {
            return elementEnd + 1;
        }

        var sequenceEnd = FindSequenceEnd(text, elementEnd, end);
        var isPicture = sequenceEnd > next
            || character == BlackFlag
            || Pictures.Value.Contains(character)
            || People.Value.Contains(character);
        return isPicture
            ? sequenceEnd
            : index;
    }

    // The character at an index. Half of a pair counts as an unknown character, and the end of the
    // text as zero.
    public static int GetCharacter(string text, int index, int end)
    {
        const int Replacement = 0xFFFD;
        if (index >= end)
        {
            return 0;
        }

        if (!char.IsSurrogate(text[index]))
        {
            return text[index];
        }

        return index + 1 < end && char.IsSurrogatePair(text[index], text[index + 1])
            ? char.ConvertToUtf32(text[index], text[index + 1])
            : Replacement;
    }

    public static int GetLength(int character)
    {
        return character > char.MaxValue
            ? 2
            : 1;
    }

    private static Lazy<CharacterRanges> Load(string resourceName)
    {
        return new Lazy<CharacterRanges>(() => CharacterRanges.Load(typeof(EmojiScanner).Assembly, resourceName));
    }

    private static bool IsRegionalIndicator(int character)
    {
        return character is >= FirstRegionalIndicator and <= LastRegionalIndicator;
    }

    private static bool IsSkinTone(int character)
    {
        return character is >= FirstSkinTone and <= LastSkinTone;
    }

    private static bool IsSymbol(int character)
    {
        return Symbols.Value.Contains(character) && !IsRegionalIndicator(character) && !IsSkinTone(character);
    }

    // A black flag with letters is that of a region such as Scotland. The letters are invisible
    // characters.
    private static int? FindFlagEnd(string text, int index, int end)
    {
        var start = index;
        var character = GetCharacter(text, index, end);
        while (character is >= FirstTag and <= LastTag)
        {
            index += GetLength(character);
            character = GetCharacter(text, index, end);
        }

        return index > start && character == EndTag
            ? index + GetLength(EndTag)
            : null;
    }

    // A symbol together with its selector or with a skin tone
    private static int FindElementEnd(string text, int index, int end)
    {
        var character = GetCharacter(text, index, end);
        var next = index + GetLength(character);
        var following = GetCharacter(text, next, end);
        var isComplete = following == PictureSelector || (IsSkinTone(following) && People.Value.Contains(character));
        return isComplete
            ? next + GetLength(following)
            : next;
    }

    // Several symbols with a joiner between them are one picture, for example a family.
    private static int FindSequenceEnd(string text, int index, int end)
    {
        while (GetCharacter(text, index, end) == ZeroWidthJoiner && IsSymbol(GetCharacter(text, index + 1, end)))
        {
            index = FindElementEnd(text, index + 1, end);
        }

        return index;
    }
}
