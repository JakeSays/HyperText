using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// Finds out whether a document announces a dark design with the element "meta". Many messages do so, because some mail programs only support
// this and not the property "color-scheme".
internal static class PageColorScheme
{
    private const string SchemeName = "color-scheme";

    // The value of "color-scheme" for all elements that do not set the property, or null
    public static CssListValue? Find(Document document, CssParserContext context)
    {
        if (document.DocumentElement is not { } root)
        {
            return null;
        }

        foreach (var node in root.Descendants)
        {
            if (node is Element element && IsSetBy(element) && Parse(element.GetAttribute(HtmlAttribute.Content) ?? "", context) is { } value)
            {
                return value as CssListValue;
            }
        }

        return null;
    }

    public static bool IsSetBy(Element element)
    {
        return element.Tag is HtmlTag.Meta && string.Equals(element.GetAttribute(HtmlAttribute.Name), SchemeName, StringComparison.OrdinalIgnoreCase);
    }

    private static CssValue? Parse(string text, CssParserContext context)
    {
        var declarations = new List<CssDeclaration>();
        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        new CssDeclarationParser(stream, context).ReadValue(CssPropertyId.ColorScheme, SchemeName, false, declarations);
        return declarations is [var declaration]
            ? declaration.Value
            : null;
    }
}
