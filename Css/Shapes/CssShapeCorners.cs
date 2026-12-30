using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// The round corners of a rectangle in a function such as "inset()".
internal sealed class CssShapeCorners
{
    // The horizontal radii, starting at the top left and going clockwise
    public CssSidesValue Horizontal { get; }

    public CssSidesValue Vertical { get; }

    public CssShapeCorners(CssSidesValue horizontal, CssSidesValue vertical)
    {
        Horizontal = horizontal;
        Vertical = vertical;
    }

    // Each list contains one to four radii.
    public static CssShapeCorners Create(ImmutableArray<CssValue> horizontal, ImmutableArray<CssValue> vertical)
    {
        return new CssShapeCorners(new CssSidesValue(horizontal), new CssSidesValue(vertical));
    }

    public CssShapeCorners Compute(CssValueContext context)
    {
        return new CssShapeCorners((CssSidesValue)Horizontal.Compute(context), (CssSidesValue)Vertical.Compute(context));
    }

    // Corners with a radius of zero are the usual ones, so the text does not contain them.
    public void AppendTo(StringBuilder output)
    {
        var horizontal = Horizontal.ToString();
        var vertical = Vertical.ToString();
        if (horizontal == vertical && horizontal is "0px")
        {
            return;
        }

        output.Append(" round ").Append(horizontal);
        if (horizontal != vertical)
        {
            output.Append(" / ").Append(vertical);
        }
    }
}
