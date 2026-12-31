using System;
using System.Text;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The name of a font, such as "Times New Roman". The names of generic fonts are keywords instead.
internal sealed class CssFontFamilyValue : CssValue
{
    public string Name { get; }

    public CssFontFamilyValue(string name)
    {
        Name = name;
    }

    public override void AppendTo(StringBuilder output)
    {
        if (NeedsQuotes(Name))
        {
            CssTextFormat.AppendString(output, Name);
        }
        else
        {
            output.Append(Name);
        }
    }

    // Quotes are necessary if the name also has another meaning. Browsers show them around a name
    // with spaces too.
    private static bool NeedsQuotes(ReadOnlySpan<char> name)
    {
        if (CssIdentifierRules.IsUniversalKeyword(name) || name.Equals("default", StringComparison.OrdinalIgnoreCase) || IsGeneric(name))
        {
            return true;
        }

        var start = name.StartsWith('-')
            ? 1
            : 0;
        if (name.Length == start || !CssCharacters.IsNameStart(name[start]))
        {
            return true;
        }

        foreach (var character in name[start..])
        {
            if (!CssCharacters.IsName(character))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsGeneric(ReadOnlySpan<char> name)
    {
        return name.Length <= CssValueKeywords.MaximumLength
            && CssValueReader.FindKeyword(name) is { } keyword
            && keyword is not CssValueKeyword.WebkitBody
            && CssValueReader.IsGenericFont(keyword);
    }
}
