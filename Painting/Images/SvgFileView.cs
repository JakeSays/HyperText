using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Painting.Display;

namespace HyperText.Painting.Images;

// An SVG file as an element of the page displays it. The address of the element can select a part of the file.
internal sealed class SvgFileView : ImageFile
{
    private readonly SvgFile _file;
    private readonly ReplacedContent _naturalSize;

    // The part of the file, or null for the whole file
    public SvgView? Part { get; }

    // Whether the element is an "object" or "embed". As in browsers, it is a window for the file then, so the property "object-fit" does not have an effect. The
    // view box of a drawing always fits into the window, and a drawing that lacks one keeps its own scale.
    public bool IsFrame { get; }

    // The same part for an "object" or "embed"
    public SvgFileView Frame => field ??= new SvgFileView(_file, _naturalSize, Part, true);

    public override ImageAnimation? Animation => _file.Animation;

    public SvgFileView(SvgFile file, ReplacedContent naturalSize, SvgView? part, bool isFrame = false)
    {
        _file = file;
        _naturalSize = naturalSize;
        Part = part;
        IsFrame = isFrame;
    }

    public override ReplacedContent CreateContent(float density)
    {
        return _naturalSize.Scale(1 / density, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        return GetImage(size, Vector2.One, zoom, isDark);
    }

    // The scale tells how much the caller distorts the image.
    public PaintImage? GetImage(Vector2 size, Vector2 scale, float zoom, bool isDark)
    {
        return _file.GetImage(this, size, scale, zoom, isDark);
    }
}
