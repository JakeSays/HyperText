using System;
using System.Collections.Generic;
using System.Globalization;

namespace HyperText.Dom.Forms;

// The properties that a pattern can use, such as "\p{Lu}". .NET only has the general categories of the characters, so the
// result is null for the others, such as the script.
internal static class UnicodeProperties
{
    private const int LastAscii = 0x7F;

    private static readonly Dictionary<string, UnicodeCategory[]> Categories = CreateCategories();

    public static CodePointSet? Find(string text)
    {
        var separator = text.IndexOf('=', StringComparison.Ordinal);
        if (separator >= 0)
        {
            return text[..separator] is "General_Category" or "gc"
                ? FindCategory(text[(separator + 1)..])
                : null;
        }

        return text switch
        {
            "Any" => CodePointSet.Everything,
            "ASCII" => CodePointSet.Create(0, LastAscii),
            "ASCII_Hex_Digit" or "AHex" => CodePointSet.Create('0', '9', 'A', 'F', 'a', 'f'),
            "Assigned" => CodePointSet.CreateFromCategories(UnicodeCategory.OtherNotAssigned).Invert(),
            _ => FindCategory(text),
        };
    }

    private static CodePointSet? FindCategory(string name)
    {
        return Categories.TryGetValue(name, out var categories)
            ? CodePointSet.CreateFromCategories(categories)
            : null;
    }

    private static Dictionary<string, UnicodeCategory[]> CreateCategories()
    {
        var categories = new Dictionary<string, UnicodeCategory[]>();
        Add(categories, "Lu", "Uppercase_Letter", UnicodeCategory.UppercaseLetter);
        Add(categories, "Ll", "Lowercase_Letter", UnicodeCategory.LowercaseLetter);
        Add(categories, "Lt", "Titlecase_Letter", UnicodeCategory.TitlecaseLetter);
        Add(categories, "LC", "Cased_Letter", UnicodeCategory.UppercaseLetter, UnicodeCategory.LowercaseLetter, UnicodeCategory.TitlecaseLetter);
        Add(categories, "Lm", "Modifier_Letter", UnicodeCategory.ModifierLetter);
        Add(categories, "Lo", "Other_Letter", UnicodeCategory.OtherLetter);
        Add(
            categories,
            "L",
            "Letter",
            UnicodeCategory.UppercaseLetter,
            UnicodeCategory.LowercaseLetter,
            UnicodeCategory.TitlecaseLetter,
            UnicodeCategory.ModifierLetter,
            UnicodeCategory.OtherLetter);
        Add(categories, "Mn", "Nonspacing_Mark", UnicodeCategory.NonSpacingMark);
        Add(categories, "Mc", "Spacing_Mark", UnicodeCategory.SpacingCombiningMark);
        Add(categories, "Me", "Enclosing_Mark", UnicodeCategory.EnclosingMark);
        Add(categories, "M", "Mark", UnicodeCategory.NonSpacingMark, UnicodeCategory.SpacingCombiningMark, UnicodeCategory.EnclosingMark);
        categories.Add("Combining_Mark", categories["M"]);
        Add(categories, "Nd", "Decimal_Number", UnicodeCategory.DecimalDigitNumber);
        categories.Add("digit", categories["Nd"]);
        Add(categories, "Nl", "Letter_Number", UnicodeCategory.LetterNumber);
        Add(categories, "No", "Other_Number", UnicodeCategory.OtherNumber);
        Add(categories, "N", "Number", UnicodeCategory.DecimalDigitNumber, UnicodeCategory.LetterNumber, UnicodeCategory.OtherNumber);
        Add(categories, "Pc", "Connector_Punctuation", UnicodeCategory.ConnectorPunctuation);
        Add(categories, "Pd", "Dash_Punctuation", UnicodeCategory.DashPunctuation);
        Add(categories, "Ps", "Open_Punctuation", UnicodeCategory.OpenPunctuation);
        Add(categories, "Pe", "Close_Punctuation", UnicodeCategory.ClosePunctuation);
        Add(categories, "Pi", "Initial_Punctuation", UnicodeCategory.InitialQuotePunctuation);
        Add(categories, "Pf", "Final_Punctuation", UnicodeCategory.FinalQuotePunctuation);
        Add(categories, "Po", "Other_Punctuation", UnicodeCategory.OtherPunctuation);
        Add(
            categories,
            "P",
            "Punctuation",
            UnicodeCategory.ConnectorPunctuation,
            UnicodeCategory.DashPunctuation,
            UnicodeCategory.OpenPunctuation,
            UnicodeCategory.ClosePunctuation,
            UnicodeCategory.InitialQuotePunctuation,
            UnicodeCategory.FinalQuotePunctuation,
            UnicodeCategory.OtherPunctuation);
        categories.Add("punct", categories["P"]);
        Add(categories, "Sm", "Math_Symbol", UnicodeCategory.MathSymbol);
        Add(categories, "Sc", "Currency_Symbol", UnicodeCategory.CurrencySymbol);
        Add(categories, "Sk", "Modifier_Symbol", UnicodeCategory.ModifierSymbol);
        Add(categories, "So", "Other_Symbol", UnicodeCategory.OtherSymbol);
        Add(categories, "S", "Symbol", UnicodeCategory.MathSymbol, UnicodeCategory.CurrencySymbol, UnicodeCategory.ModifierSymbol, UnicodeCategory.OtherSymbol);
        Add(categories, "Zs", "Space_Separator", UnicodeCategory.SpaceSeparator);
        Add(categories, "Zl", "Line_Separator", UnicodeCategory.LineSeparator);
        Add(categories, "Zp", "Paragraph_Separator", UnicodeCategory.ParagraphSeparator);
        Add(categories, "Z", "Separator", UnicodeCategory.SpaceSeparator, UnicodeCategory.LineSeparator, UnicodeCategory.ParagraphSeparator);
        Add(categories, "Cc", "Control", UnicodeCategory.Control);
        categories.Add("cntrl", categories["Cc"]);
        Add(categories, "Cf", "Format", UnicodeCategory.Format);
        Add(categories, "Cs", "Surrogate", UnicodeCategory.Surrogate);
        Add(categories, "Co", "Private_Use", UnicodeCategory.PrivateUse);
        Add(categories, "Cn", "Unassigned", UnicodeCategory.OtherNotAssigned);
        Add(
            categories,
            "C",
            "Other",
            UnicodeCategory.Control,
            UnicodeCategory.Format,
            UnicodeCategory.Surrogate,
            UnicodeCategory.PrivateUse,
            UnicodeCategory.OtherNotAssigned);
        return categories;
    }

    private static void Add(Dictionary<string, UnicodeCategory[]> categories, string shortName, string longName, params UnicodeCategory[] values)
    {
        categories.Add(shortName, values);
        categories.Add(longName, values);
    }
}
