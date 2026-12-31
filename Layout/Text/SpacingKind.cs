namespace HyperText.Layout.Text;

// The classes of characters for the property "text-autospace". See
// https://unicode.org/reports/tr59/.
internal enum SpacingKind : byte
{
    // The character never gets a space.
    Other,

    // A letter or digit that gets a space beside an ideograph.
    Narrow,

    // A punctuation mark that is like a letter, but only in Chinese.
    Conditional,

    // An ideograph, or a letter in the same size
    Wide,
}
