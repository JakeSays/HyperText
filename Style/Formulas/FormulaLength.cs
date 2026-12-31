using HyperText.Css.Values;

namespace HyperText.Style.Formulas;

// A length in an attribute of a formula. Units such as "em" depend on the element, so this is not a
// number of pixels yet.
internal readonly struct FormulaLength
{
    public FormulaAttribute Attribute { get; }

    public CssNumericValue Value { get; }

    public FormulaLength(FormulaAttribute attribute, CssNumericValue value)
    {
        Attribute = attribute;
        Value = value;
    }
}
