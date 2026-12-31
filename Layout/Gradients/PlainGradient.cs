using System.Numerics;
using HyperText.Css.Colors;

namespace HyperText.Layout.Gradients;

// A gradient that lacks the room for more than one color, for example because its radius is zero
internal sealed class PlainGradient : Gradient
{
    public CssColor Color => Colors[0].Color;

    public PlainGradient(CssColor color)
        : base([new GradientColor(0, color)], GradientSpread.Pad)
    {
    }

    protected override float? FindPosition(Vector2 point)
    {
        return 0;
    }
}
