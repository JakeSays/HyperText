using HyperText.Css;
using HyperText.Css.Properties;

namespace HyperText.Style.Animations;

// The value of one property at a certain step of an animation
internal sealed class PropertyKeyframe
{
    // The part of the time, from 0 to 1. It can be outside of these limits if it is a place such as
    // "entry 25%".
    public double Offset { get; }

    // The speed from here to the next step
    public EasingFunction Easing { get; }

    // How the value combines with the usual value of the property: "replace", "add" or "accumulate"
    public CssValueKeyword Composition { get; }

    // The declaration, or null for the usual value of the property
    public CssDeclaration? Declaration { get; }

    public PropertyKeyframe(double offset, EasingFunction easing, CssValueKeyword composition, CssDeclaration? declaration)
    {
        Offset = offset;
        Easing = easing;
        Composition = composition;
        Declaration = declaration;
    }
}
