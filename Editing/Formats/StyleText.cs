using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Rules;
using HyperText.Dom;

namespace HyperText.Editing.Formats;

// Changes single properties in the "style" attribute of an element. All other properties stay
// exactly as they are, also those that only other applications understand.
internal static class StyleText
{
    private const char Separator = ';';
    private const char ValueSeparator = ':';

    private static readonly CssParserContext Context = new(true, false, CssParserOptions.Default);

    // The last value of a property, or null
    public static string? Find(Element element, string property)
    {
        string? result = null;
        foreach (var declaration in Split(element.GetAttribute(HtmlAttribute.Style) ?? ""))
        {
            if (HasName(declaration, property))
            {
                result = declaration[(declaration.IndexOf(ValueSeparator) + 1)..].Trim();
            }
        }

        return result;
    }

    // Whether the attribute defines a property, either directly or with a shorthand such as "font"
    public static bool IsSet(Element element, string property)
    {
        return Split(element.GetAttribute(HtmlAttribute.Style) ?? "").Exists(declaration => HasName(declaration, property) || Includes(declaration, property));
    }

    // The declarations that only other applications understand, for example "mso-line-height-rule:
    // exactly" for Outlook
    public static List<string> FindUnknown(Element element)
    {
        const string CustomPrefix = "--";
        var declarations = Split(element.GetAttribute(HtmlAttribute.Style) ?? "");
        declarations.RemoveAll(static declaration =>
        {
            var name = FindName(declaration);
            return name.IsEmpty || name.StartsWith(CustomPrefix) || FindProperty(declaration) is not null;
        });
        return declarations;
    }

    // Adds declarations at the end.
    public static string Join(string? text, List<string> declarations)
    {
        const string Separators = "; ";
        return string.IsNullOrEmpty(text)
            ? string.Join(Separators, declarations)
            : string.Join(Separators, [text.TrimEnd(' ', Separator), .. declarations]);
    }

    // Sets a property, or removes it if the value is null.
    public static void Set(Element element, string property, string? value)
    {
        var text = element.GetAttribute(HtmlAttribute.Style);
        if (text is null && value is null)
        {
            return;
        }

        var declarations = Split(text ?? "");
        var index = declarations.FindIndex(declaration => HasName(declaration, property));
        var shorthandIndex = declarations.FindLastIndex(declaration => Includes(declaration, property));
        if (shorthandIndex >= 0 && (value is null || index >= 0))
        {
            // The property can only change alone if the parts of the shorthand are declarations of
            // their own.
            declarations = ReplaceShorthands(declarations, property);
            index = declarations.FindIndex(declaration => HasName(declaration, property));
        }

        declarations.RemoveAll(declaration => HasName(declaration, property));
        if (value is not null)
        {
            // An existing property keeps its place, because the order can matter for shorthands.
            var place = index < 0
                ? declarations.Count
                : Math.Min(index, declarations.Count);
            declarations.Insert(place, $"{property}: {value}");
        }
        else if (index < 0)
        {
            return;
        }

        if (declarations.Count == 0)
        {
            element.RemoveAttribute(HtmlAttribute.Style);
        }
        else
        {
            element.SetAttribute(HtmlAttribute.Style, string.Join("; ", declarations));
        }
    }

    // Sets a property for a purpose. A quote can have style sheets with rules that win against a
    // normal declaration, and then this one gets the highest priority.
    public static void Force(Element element, string property, string value, Func<bool> hasEffect)
    {
        const string Priority = " !important";
        Set(element, property, value);
        if (hasEffect())
        {
            return;
        }

        Set(element, property, value + Priority);
        if (!hasEffect())
        {
            // The priority is not the reason.
            Set(element, property, value);
        }
    }

    // Sets a shorthand such as "border", and removes everything that it replaces. The new
    // declaration is the last one.
    public static void SetShorthand(Element element, string shorthand, string value)
    {
        var declarations = Split(element.GetAttribute(HtmlAttribute.Style) ?? "");
        declarations.RemoveAll(declaration => HasName(declaration, shorthand) || IsReplaced(declaration, shorthand));
        declarations.Add($"{shorthand}: {value}");
        element.SetAttribute(HtmlAttribute.Style, string.Join("; ", declarations));
    }

    // Whether a shorthand sets everything that a declaration sets
    private static bool IsReplaced(string declaration, string shorthand)
    {
        if (FindProperty(declaration) is not { } property)
        {
            return false;
        }

        if (!CssProperties.IsShorthand(property))
        {
            return Includes(shorthand + ValueSeparator, FindName(declaration).ToString().ToLowerInvariant());
        }

        var longhands = CssProperties.GetLonghands(CssProperties.Find(shorthand)!.Value);
        foreach (var longhand in CssProperties.GetLonghands(property))
        {
            if (!longhands.Contains(longhand))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasName(string declaration, string property)
    {
        return FindName(declaration).Equals(property, StringComparison.OrdinalIgnoreCase);
    }

    // The text before the colon, or an empty one if the declaration is not valid
    private static ReadOnlySpan<char> FindName(string declaration)
    {
        var index = declaration.IndexOf(ValueSeparator);
        return declaration.AsSpan(0, Math.Max(index, 0)).Trim();
    }

    // The property that a declaration sets, or null if our style engine does not know it
    private static CssPropertyId? FindProperty(string declaration)
    {
        var name = FindName(declaration).ToString();
        return CssProperties.Find(name.ToLowerInvariant());
    }

    // Whether a declaration is a shorthand with the property as one of its parts
    private static bool Includes(string declaration, string property)
    {
        return FindProperty(declaration) is { } shorthand
            && CssProperties.IsShorthand(shorthand)
            && CssProperties.Find(property) is { } part
            && CssProperties.GetLonghands(shorthand).Contains(part);
    }

    private static List<string> ReplaceShorthands(List<string> declarations, string property)
    {
        var result = new List<string>();
        foreach (var declaration in declarations)
        {
            if (!Includes(declaration, property))
            {
                result.Add(declaration);
                continue;
            }

            foreach (var part in new CssRuleParser(declaration, Context).ReadInlineStyle())
            {
                // A shorthand also sets everything that it does not mention. For most of these
                // properties, nothing else would set them.
                var isInitial = part.Value.ToString() == CssInitialValues.GetValue(part.Property).ToString();
                if (!isInitial || part.Property is CssPropertyId.FontStyle or CssPropertyId.FontWeight or CssPropertyId.LineHeight)
                {
                    result.Add(part.ToString().TrimEnd(Separator));
                }
            }
        }

        return result;
    }

    // A semicolon in quotes or parentheses is a part of the value, for example in a URI.
    private static List<string> Split(string text)
    {
        var declarations = new List<string>();
        var start = 0;
        var depth = 0;
        var quote = '\0';
        for (var i = 0; i <= text.Length; i++)
        {
            var isEnd = i == text.Length || (text[i] == Separator && depth == 0 && quote == '\0');
            if (isEnd)
            {
                var declaration = text[start..i].Trim();
                if (declaration.Length > 0)
                {
                    declarations.Add(declaration);
                }

                start = i + 1;
                continue;
            }

            switch (text[i])
            {
                case '\\':
                    i++;
                    break;
                case '"' or '\'' when quote == '\0':
                    quote = text[i];
                    break;
                case var character when character == quote:
                    quote = '\0';
                    break;
                case '(' when quote == '\0':
                    depth++;
                    break;
                case ')' when quote == '\0' && depth > 0:
                    depth--;
                    break;
                default:
                    break;
            }
        }

        return declarations;
    }
}
