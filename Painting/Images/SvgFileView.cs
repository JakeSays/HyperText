using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Painting.Display;

namespace HyperText.Painting.Images;

// An SVG file as an element of the page displays it. The URI of the element can select a part of
// the file.
internal sealed class SvgFileView : ImageFile
{
    private readonly SvgFile _file;
    private readonly ReplacedContent _naturalSize;

    // The part of the file, or null for the whole file
    public SvgView? Part { get; }

    public override bool IsFrame { get; }

    // The same part for an "object" or "embed"
    public override SvgFileView Frame => field ??= new SvgFileView(_file, _naturalSize, Part, true);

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

    // The scale is the factor by which the caller distorts the image.
    public PaintImage? GetImage(Vector2 size, Vector2 scale, float zoom, bool isDark)
    {
        return _file.GetImage(this, size, scale, zoom, isDark);
    }
}
