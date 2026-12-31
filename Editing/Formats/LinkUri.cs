using System;
using HyperText.Dom.Uris;

namespace HyperText.Editing.Formats;

// The URIs that a user types for a link
internal static class LinkUri
{
    private const char ProtocolEnd = ':';

    // Adds the protocol that people usually leave out. The result is null if the URI would run a
    // script or is empty.
    public static string? Complete(string uri)
    {
        const string SafeProtocol = "https://";
        const string MailProtocol = "mailto:";
        const char PlaceMark = '#';
        const char MailMark = '@';
        var text = uri.Trim();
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
    private static bool HasProtocol(string uri)
    {
        var end = uri.IndexOf(ProtocolEnd);
        if (end <= 0 || !char.IsAsciiLetter(uri[0]) || (end + 1 < uri.Length && char.IsAsciiDigit(uri[end + 1]) && !IsPhone(uri)))
        {
            return false;
        }

        foreach (var character in uri.AsSpan(0, end))
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('+' or '-' or '.'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsPhone(string uri)
    {
        return uri.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) || uri.StartsWith("sms:", StringComparison.OrdinalIgnoreCase);
    }

    // Browsers ignore some characters in the protocol, so only their own parser can decide.
    private static bool IsScript(string uri)
    {
        return WebUri.Parse(uri)?.Protocol is "javascript:" or "vbscript:" or "data:";
    }
}
