namespace HyperText.Painting.Fonts;

// Which fonts a character can use that is both a simple sign and a colorful picture. An invisible selector after it can choose one of them, and
// the style is for all others.
internal enum EmojiStyle : byte
{
    // The first font with the character, regardless of the selectors in the text
    Any,

    // The first font that fits to the selector after the character. Every font fits if the selector is missing.
    Selected,

    // Simple signs
    Text,

    // Colorful pictures
    Picture,

    // The form that Unicode recommends for each character
    Recommended,
}
