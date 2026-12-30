using System.Text;

namespace HyperText.Css.Values;

// An image in the place of a border with all its parts, such as "url(a.png) 30 / 10px round". A part is null if the source does
// not mention it.
internal sealed class CssBorderImageValue : CssValue
{
    public CssValue? Source { get; }

    public CssImageSliceValue? Slice { get; }

    // The width and the outset are only possible after the slice.
    public CssSidesValue? Width { get; }

    public CssSidesValue? Outset { get; }

    public CssPairValue? Repeat { get; }

    public CssBorderImageValue(CssValue? source, CssImageSliceValue? slice, CssSidesValue? width, CssSidesValue? outset, CssPairValue? repeat)
    {
        Source = source;
        Slice = slice;
        Width = width;
        Outset = outset;
        Repeat = repeat;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssBorderImageValue(
            Source?.Compute(context),
            (CssImageSliceValue?)Slice?.Compute(context),
            (CssSidesValue?)Width?.Compute(context),
            (CssSidesValue?)Outset?.Compute(context),
            Repeat);
    }

    public override void AppendTo(StringBuilder output)
    {
        var start = output.Length;
        AppendPart(output, start, " ", Source);
        AppendPart(output, start, " ", Slice);
        AppendPart(output, start, " / ", Width);
        AppendPart(output, start, " / ", Outset);
        AppendPart(output, start, " ", Repeat);
    }

    private static void AppendPart(StringBuilder output, int start, string separator, CssValue? part)
    {
        if (part is null)
        {
            return;
        }

        if (output.Length > start)
        {
            output.Append(separator);
        }

        part.AppendTo(output);
    }
}
