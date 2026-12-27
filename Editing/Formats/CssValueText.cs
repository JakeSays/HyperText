using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;

namespace Std.Html.Editing.Formats;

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
