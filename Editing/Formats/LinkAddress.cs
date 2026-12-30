using System;
using HyperText.Dom.Addresses;

namespace HyperText.Editing.Formats;

// The addresses that a user types for a link
internal static class LinkAddress
{
    private const char ProtocolEnd = ':';

    // Adds the protocol that people usually leave out. The result is null if the address would run a script or is empty.
    public static string? Complete(string address)
    {
        const string SafeProtocol = "https://";
        const string MailProtocol = "mailto:";
        const char PlaceMark = '#';
        const char MailMark = '@';
        var text = address.Trim();
        if (text.Length == 0)
        {
            return null;
        }

        if (text.StartsWith(PlaceMark))
        {
            return text;
        }

        if (HasProtocol(text))
        {
            return IsScript(text)
                ? null
                : text;
        }

        var isMail = text.Contains(MailMark) && !text.Contains('/');
        return isMail
            ? MailProtocol + text
            : SafeProtocol + text.TrimStart('/');
    }

    // The number of a port also comes after a colon, as in "example.com:8080".
    private static bool HasProtocol(string address)
    {
        var end = address.IndexOf(ProtocolEnd);
        if (end <= 0 || !char.IsAsciiLetter(address[0]) || (end + 1 < address.Length && char.IsAsciiDigit(address[end + 1]) && !IsPhone(address)))
        {
            return false;
        }

        foreach (var character in address.AsSpan(0, end))
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('+' or '-' or '.'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsPhone(string address)
    {
        return address.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) || address.StartsWith("sms:", StringComparison.OrdinalIgnoreCase);
    }

    // Browsers ignore some characters in the protocol, so only their own parser can decide.
    private static bool IsScript(string address)
    {
        return WebAddress.Parse(address)?.Protocol is "javascript:" or "vbscript:" or "data:";
    }
}
