namespace HyperText.Painting.Fonts;

// The scripts with fonts of their own for "serif" and the other general families of CSS. The language of the text selects one of them.
internal enum FontScript : byte
{
    // All other scripts, and texts in an unknown language
    Common,
    Arabic,
    Cyrillic,
    Devanagari,
    Greek,
    Japanese,
    Korean,

    // The slanted form of the Arabic script, for Urdu
    Nastaliq,
    SimplifiedChinese,
    TraditionalChinese,
}
