using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Editing.Formats;

// Reads the value of a single property.
internal static class CssValueText
{
    // The result is null if the text is not valid for the property.
    public static CssValue? Parse(CssPropertyId property, string text)
    {
        var declarations = new List<CssDeclaration>();
        var stream = new CssTokenStream(text);
        stream.SkipWhiteSpace();
        var context = new CssParserContext(true, false, CssParserOptions.Default);
        new CssDeclarationParser(stream, context).ReadValue(property, CssProperties.GetName(property), false, declarations);
        return declarations is [var declaration]
            ? declaration.Value
            : null;
    }
}
