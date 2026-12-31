using System.Globalization;
using System.Text;

namespace HyperText.Css.Values;

// An image as the mouse pointer, such as "url(hand.png) 2 4".
internal sealed class CssCursorImageValue : CssValue
{
    public CssValue Image { get; }

    // The pixel of the image that points at something. If it is null, the image itself can define
    // one.
    public int? HotspotX { get; }

    public int? HotspotY { get; }

    public CssCursorImageValue(CssValue image, int? hotspotX, int? hotspotY)
    {
        Image = image;
        HotspotX = hotspotX;
        HotspotY = hotspotY;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssCursorImageValue(Image.Compute(context), HotspotX, HotspotY);
    }

    public override void AppendTo(StringBuilder output)
    {
        Image.AppendTo(output);
        if (HotspotX is not null)
        {
            output.Append(CultureInfo.InvariantCulture, $" {HotspotX} {HotspotY}");
        }
    }
}
