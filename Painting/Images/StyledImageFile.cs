using System.Numerics;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Painting.Images;

// An image that a style describes completely, such as a gradient. It fills every size.
internal sealed class StyledImageFile : ImageFile
{
    private readonly StyleImage _image;
    private readonly ComputedStyle _style;
    private readonly RenderingLimits _limits;

    public StyledImageFile(StyleImage image, ComputedStyle style, RenderingLimits limits)
    {
        _image = image;
        _style = style;
        _limits = limits;
    }

    // The colors of the text can change, and a new layout is not necessary then.
    public StyledImageFile WithStyle(ComputedStyle style)
    {
        return new StyledImageFile(_image, style, _limits);
    }

    public override ReplacedContent CreateContent(float density)
    {
        return ReplacedContent.Undefined.Scale(1, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        if (size is not { X: > 0, Y: > 0 })
        {
            return null;
        }

        var list = new DisplayListBuilder(_limits);
        _image.Draw(list, _style, PaintRect.FromSize(0, 0, size.X, size.Y));
        return new DrawnImage(list.Build(), size.X, size.Y);
    }
}
