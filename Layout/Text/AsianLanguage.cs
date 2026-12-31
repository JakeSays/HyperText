namespace HyperText.Layout.Text;

// The languages with ideographs. Their punctuation marks and the lines at their text have different
// places.
internal enum AsianLanguage : byte
{
    // Any other language, or an unknown one
    None,
    Japanese,
    Korean,
    SimplifiedChinese,
    TraditionalChinese,
}
