using System;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The values that properties have if a document does not set them. The parser creates each of them
// at its first use.
internal static class CssInitialValues
{
    private static readonly CssValue?[] Values = new CssValue?[CssProperties.Count];

    // The property must not be a shorthand.
    public static CssValue GetValue(CssPropertyId property)
    {
        return FindValue(property) ?? throw new InvalidOperationException($"The initial value of the property {property} is not valid.");
    }

    // The result is null if the parser does not support the property yet.
    public static CssValue? FindValue(CssPropertyId property)
    {
        // Two threads can create the same value at the same time. Then the last one stays, which
        // does not matter.
        return Values[(int)property] ??= Read(property);
    }

    private static CssValue? Read(CssPropertyId property)
    {
        var context = CssParserContext.Default;
        var stream = new CssTokenStream(CssProperties.GetInitialText(property));
        var values = new CssValueReader(stream, context, CssValueMode.BuiltIn);
        values.Start(property, false);
        return values.ReadLonghand(property);
    }
}
