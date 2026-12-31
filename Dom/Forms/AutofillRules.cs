using System;
using System.Collections.Generic;

namespace HyperText.Dom.Forms;

// Reads the "autocomplete" attribute of a form field. Its last word is the kind of data, and the
// words in front of it distinguish several sets of data, such as two addresses.
internal static class AutofillRules
{
    private const string OnKeyword = "on";
    private const string OffKeyword = "off";
    private const string CredentialKeyword = "webauthn";
    private const string SectionPrefix = "section-";

    private static readonly HashSet<string> GeneralFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "name", "honorific-prefix", "given-name", "additional-name", "family-name", "honorific-suffix", "nickname",
        "organization-title", "username", "new-password", "current-password", "one-time-code", "organization",
        "street-address", "address-line1", "address-line2", "address-line3", "address-level4", "address-level3",
        "address-level2", "address-level1", "country", "country-name", "postal-code", "cc-name", "cc-given-name",
        "cc-additional-name", "cc-family-name", "cc-number", "cc-exp", "cc-exp-month", "cc-exp-year", "cc-csc", "cc-type",
        "transaction-currency", "transaction-amount", "language", "bday", "bday-day", "bday-month", "bday-year", "sex",
        "url", "photo",
    };

    // Only these can belong to a place such as "work".
    private static readonly HashSet<string> ContactFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "tel", "tel-country-code", "tel-national", "tel-area-code", "tel-local", "tel-local-prefix", "tel-local-suffix",
        "tel-extension", "email", "impp",
    };

    // The result is an empty string if the attribute is missing or not valid.
    public static string Normalize(string? value, bool isHidden)
    {
        if (value is null)
        {
            return "";
        }

        var words = AsciiLetters.ToLower(AsciiWhiteSpace.Collapse(value)).Split(' ');
        var index = words.Length - 1;
        if (words[index] is OnKeyword or OffKeyword)
        {
            // The value of a hidden field always comes from the author.
            return words.Length == 1 && !isHidden
                ? words[0]
                : "";
        }

        if (words[index] is CredentialKeyword)
        {
            if (index == 0)
            {
                return words[0];
            }

            index--;
        }

        var isContact = ContactFields.Contains(words[index]);
        if (!isContact && !GeneralFields.Contains(words[index]))
        {
            return "";
        }

        index--;
        if (index >= 0 && isContact && words[index] is "home" or "work" or "mobile" or "fax" or "pager")
        {
            index--;
        }

        if (index >= 0 && words[index] is "shipping" or "billing")
        {
            index--;
        }

        if (index == 0 && words[0].StartsWith(SectionPrefix, StringComparison.Ordinal))
        {
            index--;
        }

        return index < 0
            ? string.Join(' ', words)
            : "";
    }
}
