using System;
using System.Buffers;
using HyperText.Dom.Addresses;

namespace HyperText.Dom.Forms;

// What counts as a mail address in a form field. The HTML Standard has a simpler definition than the mail standards, which
// also allow comments and quotation marks.
internal static class MailAddressRules
{
    private const int MaximumLabelLength = 63;
    private const string Digits = "0123456789";
    private const string Letters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    private static readonly SearchValues<char> NameCharacters = SearchValues.Create(Letters + Digits + ".!#$%&'*+/=?^_`{|}~-");
    private static readonly SearchValues<char> LabelCharacters = SearchValues.Create(Letters + Digits + "-");

    public static bool IsValid(string text)
    {
        var separator = text.IndexOf('@', StringComparison.Ordinal);
        if (separator <= 0 || text.AsSpan(0, separator).ContainsAnyExcept(NameCharacters))
        {
            return false;
        }

        // A domain can contain letters of any language. The network has another form for it.
        if (!DomainNames.ConvertToAscii(text[(separator + 1)..], out var domain))
        {
            return false;
        }

        foreach (var range in domain.AsSpan().Split('.'))
        {
            if (!IsValidLabel(domain.AsSpan(range)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsValidLabel(ReadOnlySpan<char> label)
    {
        return label.Length is > 0 and <= MaximumLabelLength
            && !label.ContainsAnyExcept(LabelCharacters)
            && !label.StartsWith('-')
            && !label.EndsWith('-');
    }
}
