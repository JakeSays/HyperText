using System;
using System.Text;
using HyperText.Parsing;

namespace HyperText.Style.Rules;

// Finds the encoding of a style sheet, as the standard "CSS Syntax" describes it.
internal static class StyleSheetDecoder
{
    private const string Rule = "@charset \"";
    private const int MaximumRuleLength = 1024;

    // The encoding from the server is more important than the one in the style sheet.
    public static string Decode(ReadOnlySpan<byte> bytes, string? encoding)
    {
        return HtmlDecoder.Decode(bytes, encoding ?? FindEncoding(bytes) ?? Encoding.UTF8.WebName).Text;
    }

    // The rule only counts at the very start, and only if it looks exactly like this.
    private static string? FindEncoding(ReadOnlySpan<byte> bytes)
    {
        var start = Encoding.Latin1.GetString(bytes[..int.Min(bytes.Length, MaximumRuleLength)]);
        if (!start.StartsWith(Rule, StringComparison.Ordinal))
        {
            return null;
        }

        var end = start.IndexOf("\";", Rule.Length, StringComparison.Ordinal);
        return end < 0
            ? null
            : start[Rule.Length..end];
    }
}
