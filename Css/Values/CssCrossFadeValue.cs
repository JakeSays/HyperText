using System.Text;

namespace Std.Html.Css.Values;

// A mixture of two images: "-webkit-cross-fade(url(a.png), url(b.png), 0.5)". Either of them can be the word "none".
internal sealed class CssCrossFadeValue : CssValue
{
    public CssValue First { get; }

    public CssValue Second { get; }

    // How much of the second image is visible, from 0 to 1.
    public CssValue Amount { get; }

    public CssCrossFadeValue(CssValue first, CssValue second, CssValue amount)
    {
        First = first;
        Second = second;
        Amount = amount;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssCrossFadeValue(First.Compute(context), Second.Compute(context), Amount.Compute(context));
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("-webkit-cross-fade(");
        First.AppendTo(output);
        output.Append(", ");
        Second.AppendTo(output);
        output.Append(", ");
        Amount.AppendTo(output);
        output.Append(')');
    }
}
