using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The values of the properties in a shorthand. They come from the style of an element or from the
// declarations of a rule.
internal abstract class CssShorthandSource
{
    // Whether the text leaves out the initial values where that is possible. Browsers do this for
    // declarations. For the styles of elements, it depends on the shorthand.
    public abstract bool OmitsInitialValues { get; }

    // The property is not a shorthand.
    public abstract CssValue GetValue(CssPropertyId property);

    // The value before the changes that browsers make for old pages, for example the word
    // "currentcolor" instead of a certain color
    public abstract CssValue GetOriginalValue(CssPropertyId property);

    // What "GetValue" returns if nothing sets the property
    public abstract CssValue GetInitialValue(CssPropertyId property);
}
