using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style.Values;

namespace HyperText.Style.Animations;

// A computed value together with the zoom that its lengths contain. The zoom of an element can
// change while a transition is running.
internal sealed class AnimatedValue
{
    private const float NoZoom = 1;

    private readonly CssValue _value;
    private readonly float _zoom;

    public AnimatedValue(CssValue value, float zoom)
    {
        _value = value;
        _zoom = zoom;
    }

    public static AnimatedValue Create(ComputedStyle style, CssPropertyId property)
    {
        return new AnimatedValue(style.GetAnimatedValue(property), style.EffectiveZoom);
    }

    // The value for another zoom. The size of a font does not contain any.
    public CssValue GetValue(CssPropertyId property, float zoom)
    {
        return zoom == _zoom || property is CssPropertyId.FontSize
            ? _value
            : _value.Compute(new ResolvedValueContext(_zoom / zoom, null));
    }

    // The comparison does not see a difference of the zoom.
    public bool IsEqual(AnimatedValue other, CssPropertyId property)
    {
        return _zoom == other._zoom || property is CssPropertyId.FontSize
            ? CssValue.AreEqual(_value, other._value)
            : GetValue(property, NoZoom).ToString() == other.GetValue(property, NoZoom).ToString();
    }
}
