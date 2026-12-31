using System.Text;
using HyperText.Css.Colors;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A shadow of a box or of text, such as "red 1px 2px 3px".
internal sealed class CssShadowValue : CssValue
{
    // The color of the text if it is null.
    public CssValue? Color { get; }

    public CssValue HorizontalOffset { get; }

    public CssValue VerticalOffset { get; }

    public CssValue? Blur { get; }

    // How much larger the shadow is than the box.
    public CssValue? Spread { get; }

    // Whether the shadow is inside of the box.
    public bool IsInset { get; }

    // Whether the shadow is that of a box, and not that of text or of a filter. Only this one has a
    // spread.
    public bool IsBoxShadow { get; }

    public CssShadowValue(
        CssValue? color,
        CssValue horizontalOffset,
        CssValue verticalOffset,
        CssValue? blur,
        CssValue? spread,
        bool isInset,
        bool isBoxShadow)
    {
        IsBoxShadow = isBoxShadow;
        Color = color;
        HorizontalOffset = horizontalOffset;
        VerticalOffset = verticalOffset;
        Blur = blur;
        Spread = spread;
        IsInset = isInset;
    }

    public override CssValue Compute(CssValueContext context)
    {
        var color = Color is null
            ? CssKeywordValue.Create(CssValueKeyword.Currentcolor)
            : CssColorComputer.Compute(Color, context);
        var zero = CssNumericValue.Create(0, CssUnit.Pixel);
        var spread = IsBoxShadow
            ? Spread?.Compute(context) ?? zero
            : null;
        return new CssShadowValue(
            color,
            HorizontalOffset.Compute(context),
            VerticalOffset.Compute(context),
            Blur?.Compute(context) ?? zero,
            spread,
            IsInset,
            IsBoxShadow);
    }

    public override void AppendTo(StringBuilder output)
    {
        if (Color is not null)
        {
            Color.AppendTo(output);
            output.Append(' ');
        }

        HorizontalOffset.AppendTo(output);
        output.Append(' ');
        VerticalOffset.AppendTo(output);
        if (Blur is not null)
        {
            output.Append(' ');
            Blur.AppendTo(output);
        }

        if (Spread is not null)
        {
            output.Append(' ');
            Spread.AppendTo(output);
        }

        if (IsInset)
        {
            output.Append(" inset");
        }
    }
}
