using System;

namespace HyperText.Fonts;

// A character that the fonts of a style lack, and what matters for the choice of another font
internal readonly struct FallbackRequest : IEquatable<FallbackRequest>
{
    // The language that stands for colorful pictures in the search for a font
    private const string EmojiLanguage = "und-Zsye";

    public int Character { get; }

    public FontTraits Traits { get; }

    // The language of the text, or an empty text. Several fonts can have the same character, and
    // the choice between them depends on the language.
    public string Language { get; }

    // Whether the character is a colorful picture.
    public bool IsEmoji { get; }

    // Whether all letters of the style have the same width.
    public bool IsMonospace { get; }

    // The first family of the style. DirectWrite prefers fonts that are similar to it. It is empty
    // on other systems.
    public string Family { get; }

    // The language for the search functions of the systems
    public string SearchLanguage => IsEmoji
        ? EmojiLanguage
        : Language;

    public FallbackRequest(int character, FontTraits traits, string language, bool isEmoji = false, bool isMonospace = false, string family = "")
    {
        Character = character;
        Traits = traits;
        Language = language;
        IsEmoji = isEmoji;
        IsMonospace = isMonospace;
        Family = family;
    }

    // The same request with a language that decides about ideographs
    public FallbackRequest WithLanguage(string language)
    {
        return new FallbackRequest(Character, Traits, language, IsEmoji, IsMonospace, Family);
    }

    public bool Equals(FallbackRequest other)
    {
        return Character == other.Character
            && Traits.Equals(other.Traits)
            && Language == other.Language
            && IsEmoji == other.IsEmoji
            && IsMonospace == other.IsMonospace
            && Family == other.Family;
    }

    public override bool Equals(object? obj)
    {
        return obj is FallbackRequest other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Character, Traits, Language, IsEmoji, IsMonospace, Family);
    }
}
