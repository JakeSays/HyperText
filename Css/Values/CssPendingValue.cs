using System.Text;

namespace HyperText.Css.Values;

// The value of a property whose shorthand contains a function such as "var()". The shorthand has to be read again for each
// element to find the value of this property.
internal sealed class CssPendingValue : CssValue
{
    public CssPropertyId Shorthand { get; }

    public CssUnparsedValue Value { get; }

    public CssPendingValue(CssPropertyId shorthand, CssUnparsedValue value)
    {
        Shorthand = shorthand;
        Value = value;
    }

    // Browsers do not show a value here, because only the shorthand has a text.
    public override void AppendTo(StringBuilder output)
    {
    }
}
