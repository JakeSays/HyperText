namespace HyperText.Parsing;

// Finds the encoding that a text most likely has because of its origin alone, for bytes that the
// detector does not recognize.
internal static class DefaultEncodingTable
{
    public static CharacterEncoding Find(EncodingHints? hints)
    {
        return FindOuter(hints?.OuterEncoding)
            ?? FindForDomain(hints?.Domain)
            ?? FindForLanguage(hints?.Language)
            ?? CharacterEncoding.Windows1252;
    }

    // The decoder only looks here for bytes that are not valid UTF-8, and UTF-16 would make all
    // tags unreadable.
    private static CharacterEncoding? FindOuter(string? label)
    {
        var encoding = EncodingRegistry.FindEncoding(label);
        return encoding is CharacterEncoding.Utf8 or CharacterEncoding.Utf16LittleEndian or CharacterEncoding.Utf16BigEndian or CharacterEncoding.Replacement
            ? null
            : encoding;
    }

    // Has the entries of Chromium's table. Chromium confuses the Arabic with the Baltic encoding
    // there.
    private static CharacterEncoding? FindForDomain(string? domain)
    {
        if (domain is null)
        {
            return null;
        }

        var topLevelDomain = domain[(domain.LastIndexOf('.') + 1)..];
        return topLevelDomain.ToLowerInvariant() switch
        {
            "au" or "bd" or "br" or "ca" or "ch" or "de" or "dk" or "et" or "fi" or "fr" or "gb" or "is" or "it" => CharacterEncoding.Windows1252,
            "nl" or "no" or "pt" or "se" or "tz" or "us" or "xa" => CharacterEncoding.Windows1252,
            "bg" or "mk" or "rs" or "ru" or "ua" => CharacterEncoding.Windows1251,
            "cz" or "hr" or "sk" => CharacterEncoding.Windows1250,
            "hu" or "pl" or "ro" or "si" => CharacterEncoding.Iso88592,
            "ee" or "lt" or "lv" => CharacterEncoding.Windows1257,
            "eg" or "ir" or "xb" => CharacterEncoding.Windows1256,
            "az" or "tr" => CharacterEncoding.Windows1254,
            "gr" => CharacterEncoding.Iso88597,
            "il" => CharacterEncoding.Windows1255,
            "th" => CharacterEncoding.Windows874,
            "vn" => CharacterEncoding.Windows1258,
            "cn" => CharacterEncoding.Gbk,
            "hk" or "tw" => CharacterEncoding.Big5,
            "jp" => CharacterEncoding.ShiftJis,
            "kr" => CharacterEncoding.EucKr,
            _ => null,
        };
    }

    // The table of the HTML Standard. The values for the languages of Chromium's own interface are
    // the same there.
    private static CharacterEncoding? FindForLanguage(string? tag)
    {
        if (tag is null)
        {
            return null;
        }

        if (EncodingHintTable.IsTraditionalChinese(tag))
        {
            return CharacterEncoding.Big5;
        }

        return EncodingHintTable.GetPrimaryLanguage(tag).ToLowerInvariant() switch
        {
            "ba" or "be" or "bg" or "kk" or "ky" or "mk" or "ru" or "sah" or "sr" or "tg" or "tt" or "uk" => CharacterEncoding.Windows1251,
            "cs" or "hr" or "sk" => CharacterEncoding.Windows1250,
            "hu" or "pl" or "ro" or "sl" => CharacterEncoding.Iso88592,
            "et" or "lt" or "lv" => CharacterEncoding.Windows1257,
            "ar" or "fa" => CharacterEncoding.Windows1256,
            "az" or "ku" or "tr" => CharacterEncoding.Windows1254,
            "el" => CharacterEncoding.Iso88597,
            "he" => CharacterEncoding.Windows1255,
            "th" => CharacterEncoding.Windows874,
            "vi" => CharacterEncoding.Windows1258,
            "zh" => CharacterEncoding.Gbk,
            "ja" => CharacterEncoding.ShiftJis,
            "ko" => CharacterEncoding.EucKr,
            _ => null,
        };
    }
}
