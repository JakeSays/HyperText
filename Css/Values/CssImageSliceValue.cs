using System.Text;

namespace HyperText.Css.Values;

// Where to cut an image so that its parts can become the sides and corners of a border.
internal sealed class CssImageSliceValue : CssValue
{
    public CssSidesValue Offsets { get; }

    // Whether the middle of the image covers the background.
    public bool IsFilled { get; }

    public CssImageSliceValue(CssSidesValue offsets, bool isFilled)
    {
        Offsets = offsets;
        IsFilled = isFilled;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssImageSliceValue((CssSidesValue)Offsets.Compute(context), IsFilled);
    }

    public override void AppendTo(StringBuilder output)
    {
        Offsets.AppendTo(output);
        if (IsFilled)
        {
            output.Append(" fill");
        }
    }
}
