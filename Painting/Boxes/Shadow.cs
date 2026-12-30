using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// A shadow of a box or of text
internal readonly struct Shadow
{
    public PaintColor Color { get; }

    public Vector2 Offset { get; }

    // The radius of the blur. The standard deviation is half of it.
    public float Blur { get; }

    public float Deviation => Blur / 2;

    public float Spread { get; }

    public bool IsInset { get; }

    private Shadow(CssShadowValue value, ComputedStyle style)
    {
        var color = value.Color is null
            ? null
            : CssColorComputer.FindColor(value.Color, style.TextColor);
        Color = PaintColor.Create(color ?? style.TextColor);
        Offset = new Vector2(ToPixels(value.HorizontalOffset), ToPixels(value.VerticalOffset));
        Blur = ToPixels(value.Blur);
        Spread = ToPixels(value.Spread);
        IsInset = value.IsInset;
    }

    // The shadows in the order of drawing. The first one of the style is on top of the others.
    public static ImmutableArray<Shadow> Create(CssValue value, ComputedStyle style)
    {
        if (value is CssShadowValue single)
        {
            return [new Shadow(single, style)];
        }

        if (value is not CssListValue list)
        {
            return [];
        }

        var shadows = ImmutableArray.CreateBuilder<Shadow>(list.Values.Length);
        for (var i = list.Values.Length - 1; i >= 0; i--)
        {
            if (list.Values[i] is CssShadowValue shadow)
            {
                shadows.Add(new Shadow(shadow, style));
            }
        }

        return shadows.DrainToImmutable();
    }

    private static float ToPixels(CssValue? length)
    {
        return length is null
            ? 0
            : StyleLength.Create(length).ToSingle(0);
    }
}
