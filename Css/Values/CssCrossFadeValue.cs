using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A mixture of two images: "-webkit-cross-fade(url(a.png), url(b.png), 0.5)". Either of them can be the word "none". The form that lacks the prefix is
// the value of an animation between two images.
internal sealed class CssCrossFadeValue : CssValue
{
    private readonly bool _hasPrefix;

    public CssValue First { get; }

    public CssValue Second { get; }

    // How much of the second image is visible, from 0 to 1.
    public CssValue Amount { get; }

    public CssCrossFadeValue(CssValue first, CssValue second, CssValue amount, bool hasPrefix = true)
    {
        First = first;
        Second = second;
        Amount = amount;
        _hasPrefix = hasPrefix;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssCrossFadeValue(First.Compute(context), Second.Compute(context), Amount.Compute(context), _hasPrefix);
    }

    public override void AppendTo(StringBuilder output)
    {
        const double FullPercentage = 100;
        if (!_hasPrefix && Amount is CssNumericValue amount)
        {
            // Here, the percentage belongs to the first image, and the second one gets the rest.
            output.Append("cross-fade(");
            First.AppendTo(output);
            output.Append(' ');
            CssNumericValue.Create((1 - amount.Number) * FullPercentage, CssUnit.Percentage).AppendTo(output);
            output.Append(", ");
            Second.AppendTo(output);
            output.Append(')');
            return;
        }

        output.Append("-webkit-cross-fade(");
        First.AppendTo(output);
        output.Append(", ");
        Second.AppendTo(output);
        output.Append(", ");
        Amount.AppendTo(output);
        output.Append(')');
    }
}
