using System;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Style.Environment;

namespace HyperText.Style;

// Returns the values of styles as text for an application. The caller brings the styles up to date
// before.
internal sealed class StyleReader
{
    private readonly StyleEngine _engine;

    // The font of text if the document does not define one
    public string DefaultFontFamily { get; set; }

    public StyleReader(StyleEngine engine, string defaultFontFamily)
    {
        _engine = engine;
        DefaultFontFamily = defaultFontFamily;
    }

    public string GetValue(Element element, string property)
    {
        return GetValue(FindStyle(element).Style, property);
    }

    // The value is null if the style sheets lack rules for the part.
    public string? FindPartValue(Element element, string part, string property)
    {
        var name = part.TrimStart(':').ToLowerInvariant();
        var style = FindStyle(element);
        var partStyle = CssPseudoElements.Find(name, false) is { } pseudoElement and not CssPseudoElement.InnerElement
            ? style.FindPseudoElement(pseudoElement)
            : style.FindInnerElement(name);
        return partStyle is not null
            ? GetValue(partStyle, property)
            : null;
    }

    // The value in a style, which can be older than the current one of its element
    public string GetValue(ComputedStyle style, string property)
    {
        if (CssIdentifierRules.IsCustomProperty(property))
        {
            return style.CustomProperties.Find(property)?.Text
                ?? FindInitialVariable(property)?.ToString()
                ?? "";
        }

        if (CssDeclarationParser.FindProperty(property) is not { } usedProperty)
        {
            throw new ArgumentException($"The property '{property}' does not exist.", nameof(property));
        }

        // Like in browsers, this property never has a value of its own.
        if (usedProperty is CssPropertyId.All)
        {
            return "";
        }

        var values = new ReportedValues(style, DefaultFontFamily);
        var value = CssProperties.IsShorthand(usedProperty)
            ? values.FindShorthand(usedProperty)
            : values.GetValue(usedProperty);
        return value?.ToString() ?? "";
    }

    // The initial value from an "@property" rule. It cannot depend on an element, so it is the same
    // for all of them.
    private CssValue? FindInitialVariable(string name)
    {
        if (_engine.Definitions.FindProperty(name)?.InitialValue is not { } value)
        {
            return null;
        }

        var context = new MediaValueContext(_engine.Environment);
        return CssColorComputer.IsColor(value)
            ? CssColorComputer.Compute(value, context)
            : value.Compute(context);
    }

    private ElementStyle FindStyle(Element element)
    {
        return element.Document == _engine.Document && element.IsConnected
            ? _engine.GetStyle(element)
            : throw new ArgumentException("The element is not in the document.", nameof(element));
    }
}
