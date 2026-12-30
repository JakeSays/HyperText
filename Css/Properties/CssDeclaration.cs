using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// One property with its value. A shorthand results in a declaration for each of its properties.
internal sealed class CssDeclaration
{
    public CssPropertyId Property { get; }

    // The name of a custom property, with "--".
    public string? CustomName { get; }

    public CssValue Value { get; }

    // The word "!important" after the value.
    public bool IsImportant { get; }

    // The property in the text, if that was a shorthand.
    public CssPropertyId? Shorthand { get; }

    // Whether the shorthand did not contain the value, so that the property has its initial one.
    public bool IsImplicit { get; }

    public string Name => CustomName ?? CssProperties.GetName(Property);

    public CssDeclaration(
        CssPropertyId property,
        CssValue value,
        bool isImportant,
        CssPropertyId? shorthand = null,
        bool isImplicit = false)
    {
        Property = property;
        Value = value;
        IsImportant = isImportant;
        Shorthand = shorthand;
        IsImplicit = isImplicit;
    }

    public CssDeclaration(string customName, CssValue value, bool isImportant)
    {
        Property = CssPropertyId.Custom;
        CustomName = customName;
        Value = value;
        IsImportant = isImportant;
    }

    public void AppendTo(StringBuilder output)
    {
        if (CustomName is null)
        {
            output.Append(CssProperties.GetName(Property));
        }
        else
        {
            CssTextFormat.AppendIdentifier(output, CustomName);
        }

        output.Append(": ");
        Value.AppendTo(output);
        if (IsImportant)
        {
            output.Append(" !important");
        }

        output.Append(';');
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
