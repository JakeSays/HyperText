using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Numerics;
using HyperText.Layout;
using HyperText.Layout.Placements;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;

namespace HyperText.Painting.Tests.Engine;

// Draws a page like an application, with nothing but the result of the engine and its values. This
// shows that nothing necessary is missing in the result. The class only knows simple looks: one
// color for each background and for each border, solid lines, and images of pixels. Everything else
// goes to the list of what is not supported.
internal sealed class ResultPainter : IDisposable
{
    private readonly SKCanvas _canvas;
    private readonly LayoutEngine _engine;
    private readonly Func<string, SKImage?> _findImage;
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly SKColorSpace _colorSpace = SKColorSpace.CreateSrgb();
    private readonly TextContrast _contrast;
    private readonly Dictionary<GlyphFont, SKTypeface> _typefaces = [];

    // For each open group, the state of the canvas before it, and whether it has a layer
    private readonly Stack<(int SaveCount, bool IsLayer)> _groups = new();
    private int _layerCount;
    private DrawingItem _item;

    // How the letters fit to the pixels. The default is that of Chrome on Linux for a screen with
    // the usual density.
    public SKFontHinting Hinting { get; set; } = SKFontHinting.Slight;

    public HashSet<string> UnsupportedLooks { get; } = [];

    // Where the picture differs because of these looks, in pixels of the canvas
    public List<SKRect> UnsupportedAreas { get; } = [];

    public ResultPainter(SKCanvas canvas, LayoutEngine engine, Func<string, SKImage?> findImage)
    {
        _canvas = canvas;
        _engine = engine;
        _findImage = findImage;
        _contrast = new TextContrast(_colorSpace);
    }

    public void Dispose()
    {
        _paint.Dispose();
        _contrast.Dispose();
        _colorSpace.Dispose();
        foreach (var typeface in _typefaces.Values)
        {
            typeface.Dispose();
        }
    }

    public void Draw(PageLayout page)
    {
        var color = ReadColor(page.CanvasColor);
        _canvas.Clear(new SKColorF(color.Channels.X, color.Channels.Y, color.Channels.Z));
        foreach (var item in page.DrawingOrder)
        {
            _item = item;
            Draw(item);
        }
    }

    private static SKRect Convert(RectangleF rect)
    {
        return new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    private static SKMatrix Convert(Matrix4x4 matrix)
    {
        return new SKMatrix(matrix.M11, matrix.M21, matrix.M41, matrix.M12, matrix.M22, matrix.M42, matrix.M14, matrix.M24, matrix.M44);
    }

    private static SKRoundRect CreateRoundRect(RectangleF rect, BoxCorners corners)
    {
        var result = new SKRoundRect();
        result.SetRectRadii(
            Convert(rect),
            [ToPoint(corners.TopLeft), ToPoint(corners.TopRight), ToPoint(corners.BottomRight), ToPoint(corners.BottomLeft)]);
        return result;

        static SKPoint ToPoint(SizeF radius)
        {
            return new SKPoint(radius.Width, radius.Height);
        }
    }

    private static SKPath CreatePath(ShapePath source)
    {
        var path = new SKPath
        {
            FillType = source.IsEvenOdd
                ? SKPathFillType.EvenOdd
                : SKPathFillType.Winding,
        };
        foreach (var segment in source.Segments)
        {
            switch (segment.Kind)
            {
                case PathSegmentKind.Move:
                    path.MoveTo(segment.End.X, segment.End.Y);
                    break;
                case PathSegmentKind.Line:
                    path.LineTo(segment.End.X, segment.End.Y);
                    break;
                case PathSegmentKind.Curve:
                    path.CubicTo(
                        segment.FirstControl.X,
                        segment.FirstControl.Y,
                        segment.SecondControl.X,
                        segment.SecondControl.Y,
                        segment.End.X,
                        segment.End.Y);
                    break;
                case PathSegmentKind.Close:
                    path.Close();
                    break;
                default:
                    throw new InvalidOperationException($"The segment {segment.Kind} is not defined.");
            }
        }

        return path;
    }

    // The inside of the border has corners that are smaller by the widths of the border.
    private static BoxCorners Shrink(BoxCorners corners, BoxEdges edges)
    {
        return new BoxCorners(
            Shrink(corners.TopLeft, edges.Left, edges.Top),
            Shrink(corners.TopRight, edges.Right, edges.Top),
            Shrink(corners.BottomRight, edges.Right, edges.Bottom),
            Shrink(corners.BottomLeft, edges.Left, edges.Bottom));

        static SizeF Shrink(SizeF radius, float horizontal, float vertical)
        {
            return radius.Width <= horizontal || radius.Height <= vertical
                ? SizeF.Empty
                : new SizeF(radius.Width - horizontal, radius.Height - vertical);
        }
    }

    // The text is that of a computed color, for example "rgba(255, 0, 0, 0.5)".
    private PaintColor ReadColor(string text)
    {
        var start = text.IndexOf('(');
        if (start < 0 || !text.StartsWith("rgb", StringComparison.Ordinal))
        {
            Report("color");
            return default;
        }

        var numbers = text[(start + 1)..^1].Split(',').Select(static part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
        var alpha = numbers.Length > 3
            ? numbers[3]
            : 1;
        return new PaintColor(new Vector3(numbers[0], numbers[1], numbers[2]) / byte.MaxValue, alpha);
    }

    private float ReadNumber(DrawingItem item, string property)
    {
        return float.Parse(_engine.GetValue(item, property), CultureInfo.InvariantCulture);
    }

    private void Draw(DrawingItem item)
    {
        switch (item.Kind)
        {
            case DrawingItemKind.PageBackground:
            case DrawingItemKind.Box:
                DrawBox(item);
                break;
            case DrawingItemKind.Image:
                DrawImage(item, item.Box!);
                break;
            case DrawingItemKind.Text:
                DrawText(item);
                break;
            case DrawingItemKind.Rule:
                Require("rule", item.Rule!.LineStyle is "solid");
                Fill(ReadColor(item.Rule!.Color));
                _canvas.DrawRect(Convert(item.Bounds), _paint);
                break;
            case DrawingItemKind.Shape:
                DrawShape(item);
                break;
            case DrawingItemKind.Symbol:
                Fill(ReadColor(_engine.GetValue(item, "-webkit-text-fill-color")));
                using (var symbol = CreatePath(item.Shape!.Path))
                {
                    _canvas.DrawPath(symbol, _paint);
                }

                break;
            case DrawingItemKind.GroupStart:
                StartGroup(item);
                break;
            case DrawingItemKind.GroupEnd:
                var (saveCount, isLayer) = _groups.Pop();
                _canvas.RestoreToCount(saveCount);
                if (isLayer)
                {
                    _layerCount--;
                }

                break;
            case DrawingItemKind.Control:
            case DrawingItemKind.ControlSymbol:
            case DrawingItemKind.BrokenImage:
            case DrawingItemKind.ImagePlaceholder:
            case DrawingItemKind.ScrollBar:
            case DrawingItemKind.ScrollCorner:
            case DrawingItemKind.Resizer:
            case DrawingItemKind.Outline:
                Report(item.Kind.ToString());
                break;
            default:
                throw new InvalidOperationException($"The item {item.Kind} is not defined.");
        }
    }

    private void Require(string look, bool isSupported)
    {
        if (!isSupported)
        {
            Report(look);
        }
    }

    private void Report(string look)
    {
        // The width of a usual shadow
        const float LargeDistance = 40;
        const float SmallDistance = 3;
        UnsupportedLooks.Add(look);
        var bounds = _item.Bounds;
        if (!look.StartsWith("border", StringComparison.Ordinal) || _item.Box is not { BorderOutline: null } box)
        {
            var distance = _item.Kind is DrawingItemKind.GroupStart or DrawingItemKind.Outline || look.EndsWith("shadow", StringComparison.Ordinal)
                ? LargeDistance
                : SmallDistance;
            AddUnsupportedArea(bounds, distance);
            return;
        }

        // The inside of a border does not depend on its look.
        bounds = box.BorderBounds;
        var edges = box.Borders;
        AddUnsupportedArea(new RectangleF(bounds.Left, bounds.Top, bounds.Width, edges.Top), SmallDistance);
        AddUnsupportedArea(new RectangleF(bounds.Left, bounds.Bottom - edges.Bottom, bounds.Width, edges.Bottom), SmallDistance);
        AddUnsupportedArea(new RectangleF(bounds.Left, bounds.Top, edges.Left, bounds.Height), SmallDistance);
        AddUnsupportedArea(new RectangleF(bounds.Right - edges.Right, bounds.Top, edges.Right, bounds.Height), SmallDistance);
    }

    private void AddUnsupportedArea(RectangleF rect, float distance)
    {
        var area = _canvas.TotalMatrix.MapRect(Convert(rect));
        area.Inflate(distance, distance);
        UnsupportedAreas.Add(area);
    }

    private void Fill(PaintColor color)
    {
        _paint.Style = SKPaintStyle.Fill;
        _paint.Shader = null;
        _paint.SetColor(new SKColorF(color.Channels.X, color.Channels.Y, color.Channels.Z, color.Alpha), _colorSpace);
    }

    private void DrawBox(DrawingItem item)
    {
        var box = item.Box!;
        Require("shadow", (item.Parts & (DrawnParts.OuterShadow | DrawnParts.InnerShadow)) == 0);
        if (item.Parts.HasFlag(DrawnParts.Background))
        {
            Require("background-image", _engine.GetValue(item, "background-image") is "none");
            Require("background-clip", _engine.GetValue(item, "background-clip") is "border-box");
            Fill(ReadColor(_engine.GetValue(item, "background-color")));
            _canvas.Save();
            if (_engine.GetValue(item, "background-attachment") is "local" && _engine.GetValue(item, "overflow-x") is not ("visible" or "clip"))
            {
                // The background belongs to the content that the user can scroll, which ends at the
                // border.
                _canvas.ClipRect(Convert(FindInside(box)));
            }

            DrawArea(box, HidesEdge(item, box));
            _canvas.Restore();
        }

        if (item.Parts.HasFlag(DrawnParts.Border))
        {
            DrawBorder(item, box);
        }
    }

    // Whether the border covers the edge of the background. With round corners, the background has
    // to be a little smaller then. Otherwise, its color would be visible in the soft edge of the
    // border.
    private bool HidesEdge(DrawingItem item, BoxPlacement box)
    {
        return item.Parts.HasFlag(DrawnParts.Border)
            && box.Borders is { Top: > 1, Right: > 1, Bottom: > 1, Left: > 1 }
            && Array.TrueForAll(
                (string[])["top", "right", "bottom", "left"],
                side => _engine.GetValue(item, $"border-{side}-style") is "solid" && ReadColor(_engine.GetValue(item, $"border-{side}-color")).Alpha == 1);
    }

    private void DrawArea(BoxPlacement box, bool isEdgeHidden)
    {
        if (box.BorderOutline is { } outline)
        {
            using var path = CreatePath(outline.Background);
            _canvas.Save();
            _canvas.ClipRect(Convert(box.BorderBounds));
            _canvas.DrawPath(path, _paint);
            _canvas.Restore();
        }
        else if (box.CornerRadii.IsZero)
        {
            _canvas.DrawRect(Convert(box.BorderBounds), _paint);
        }
        else if (isEdgeHidden)
        {
            var edges = new BoxEdges(1, 1, 1, 1);
            using var shape = CreateRoundRect(RectangleF.Inflate(box.BorderBounds, -1, -1), Shrink(box.CornerRadii, edges));
            _canvas.DrawRoundRect(shape, _paint);
        }
        else
        {
            using var shape = CreateRoundRect(box.BorderBounds, box.CornerRadii);
            _canvas.DrawRoundRect(shape, _paint);
        }
    }

    private void DrawBorder(DrawingItem item, BoxPlacement box)
    {
        var edges = box.Borders;
        var color = box.BorderOutline is { ColorSide: not PlacementSides.None and var colorSide }
            ? _engine.GetValue(item, $"border-{colorSide.ToString().ToLowerInvariant()}-color")
            : null;
        foreach (var (side, width) in ((string, float)[])[("top", edges.Top), ("right", edges.Right), ("bottom", edges.Bottom), ("left", edges.Left)])
        {
            if (width > 0 && box.BorderOutline is null or { ColorSide: PlacementSides.None })
            {
                var sideColor = _engine.GetValue(item, $"border-{side}-color");
                Require("border-style", _engine.GetValue(item, $"border-{side}-style") is "solid");
                Require("border-color", color is null || color == sideColor);
                color = sideColor;
            }
        }

        Require("border-image", _engine.GetValue(item, "border-image-source") is "none");
        Require("border-shape", box.BorderOutline is not { LineWidth: > 0 });
        if (color is null)
        {
            return;
        }

        _canvas.Save();
        if (box.BorderGap is { } gap)
        {
            _canvas.ClipRect(Convert(gap), SKClipOperation.Difference);
        }

        Fill(ReadColor(color));
        if (box.BorderOutline is { } outline)
        {
            using var outer = CreatePath(outline.Outer);
            using var inner = CreatePath(outline.Inner);
            using var ring = outer.Op(inner, SKPathOp.Difference);
            _canvas.DrawPath(ring, _paint);
        }
        else
        {
            var inside = FindInside(box);
            var radii = Shrink(box.CornerRadii, edges);
            using var outer = CreateRoundRect(box.BorderBounds, box.CornerRadii);
            if (HasRoom(inside, radii))
            {
                using var inner = CreateRoundRect(inside, radii);
                _canvas.DrawRoundRectDifference(outer, inner, _paint);
            }
            else
            {
                using var ring = new SKPath();
                ring.AddRoundRect(outer);
                using var inner = CutCorners(inside, radii);
                using var difference = ring.Op(inner, SKPathOp.Difference);
                _canvas.DrawPath(difference, _paint);
            }
        }

        _canvas.Restore();
    }

    private static RectangleF FindInside(BoxPlacement box)
    {
        var bounds = box.BorderBounds;
        var edges = box.Borders;
        return RectangleF.FromLTRB(bounds.Left + edges.Left, bounds.Top + edges.Top, bounds.Right - edges.Right, bounds.Bottom - edges.Bottom);
    }

    // Whether the corners do not overlap each other
    private static bool HasRoom(RectangleF rect, BoxCorners corners)
    {
        const float Tolerance = 0.01f;
        return corners.TopLeft.Width + corners.TopRight.Width <= rect.Width + Tolerance
            && corners.BottomLeft.Width + corners.BottomRight.Width <= rect.Width + Tolerance
            && corners.TopLeft.Height + corners.BottomLeft.Height <= rect.Height + Tolerance
            && corners.TopRight.Height + corners.BottomRight.Height <= rect.Height + Tolerance;
    }

    // Removes the area outside of each round corner from the rectangle. Skia makes the corners
    // smaller if they overlap, but in browsers, they keep their size.
    private static SKPath CutCorners(RectangleF rect, BoxCorners corners)
    {
        var result = new SKPath();
        result.AddRect(Convert(rect));
        Cut(rect.Left, rect.Top, 1, 1, corners.TopLeft);
        Cut(rect.Right, rect.Top, -1, 1, corners.TopRight);
        Cut(rect.Right, rect.Bottom, -1, -1, corners.BottomRight);
        Cut(rect.Left, rect.Bottom, 1, -1, corners.BottomLeft);
        return result;

        // The directions lead from the corner to the inside.
        void Cut(float x, float y, int horizontalDirection, int verticalDirection, SizeF radius)
        {
            using var corner = new SKPath();
            corner.AddRect(new SKRect(x, y, x + (horizontalDirection * radius.Width), y + (verticalDirection * radius.Height)).Standardized);
            using var ellipse = new SKPath();
            var center = new SKPoint(x + (horizontalDirection * radius.Width), y + (verticalDirection * radius.Height));
            ellipse.AddOval(new SKRect(center.X - radius.Width, center.Y - radius.Height, center.X + radius.Width, center.Y + radius.Height));
            corner.Op(ellipse, SKPathOp.Difference, corner);
            result.Op(corner, SKPathOp.Difference, result);
        }
    }

    private void DrawImage(DrawingItem item, BoxPlacement box)
    {
        using var image = box.ImageUri is null
            ? null
            : _findImage(box.ImageUri);
        if (image is null)
        {
            Report("image");
            return;
        }

        var isPixelated = _engine.GetValue(item, "image-rendering") is "pixelated" or "crisp-edges" or "-webkit-optimize-contrast";
        Fill(PaintColor.Black);
        _canvas.DrawImage(image, new SKRect(0, 0, image.Width, image.Height), Convert(box.ContentBounds), SkiaConversions.GetSampling(isPixelated), _paint);
    }

    private void DrawText(DrawingItem item)
    {
        var text = item.Text!;
        var hasStroke = text.IsSvgText
            ? _engine.GetValue(item, "stroke") is not "none"
            : _engine.GetValue(item, "-webkit-text-stroke-width") is not "0px";
        Require("text-shadow", _engine.GetValue(item, "text-shadow") is "none");
        Require("text-stroke", !hasStroke);
        _canvas.Save();
        if (text.LineTransform is { } transform)
        {
            _canvas.Concat(Convert(new Matrix4x4(transform)));
        }

        foreach (var line in text.Decorations)
        {
            if (!line.IsAboveText)
            {
                DrawDecoration(line);
            }
        }

        var color = text.IsSvgText
            ? FindPaint(item, "fill")
            : ReadColor(_engine.GetValue(item, "-webkit-text-fill-color"));
        if (color is { IsTransparent: false } textColor)
        {
            DrawGlyphs(text.Glyphs, textColor);
        }

        if (!text.EmphasisMarks.IsEmpty)
        {
            DrawGlyphs(text.EmphasisMarks, ReadColor(_engine.GetValue(item, "text-emphasis-color")));
        }

        foreach (var line in text.Decorations)
        {
            if (line.IsAboveText)
            {
                DrawDecoration(line);
            }
        }

        _canvas.Restore();
    }

    private void DrawDecoration(DecorationPlacement line)
    {
        Require("text-decoration", line is { Style: "solid" or "double", Color: not null });
        if (line.Color is null)
        {
            return;
        }

        Fill(ReadColor(line.Color));
        _canvas.Save();
        foreach (var gap in line.Gaps)
        {
            _canvas.ClipRect(Convert(gap), SKClipOperation.Difference);
        }

        foreach (var rect in line.Lines)
        {
            _canvas.DrawRect(Convert(rect), _paint);
        }

        _canvas.Restore();
    }

    private void DrawGlyphs(ImmutableArray<GlyphGroup> groups, PaintColor color)
    {
        const float LargeSize = 48;
        const float SyntheticSlant = -0.25f;
        var hinting = _engine.GetValue(_item, "text-rendering") is "geometricPrecision"
            ? SKFontHinting.None
            : Hinting;
        foreach (var group in groups)
        {
            var slant = group.Font.IsItalicSynthetic
                ? SyntheticSlant
                : 0;
            if (!_typefaces.TryGetValue(group.Font, out var typeface))
            {
                using var data = SKData.CreateCopy(group.Font.ReadFile());
                typeface = SKTypeface.FromData(data, group.Font.FaceIndex);
                _typefaces.Add(group.Font, typeface);
            }

            using var font = new SKFont(typeface, group.Size, group.WidthScale, slant)
            {
                Embolden = group.Font.IsBoldSynthetic,
                Hinting = hinting,
                Subpixel = true,
                Edging = SKFontEdging.SubpixelAntialias,
            };
            using var builder = new SKTextBlobBuilder();
            var run = builder.AllocatePositionedRun(font, group.Glyphs.Length);
            for (var i = 0; i < group.Glyphs.Length; i++)
            {
                run.Glyphs[i] = (ushort)group.Glyphs[i].Index;
                run.Positions[i] = new SKPoint(group.Glyphs[i].Position.X, group.Glyphs[i].Position.Y);
            }

            using var blob = builder.Build();
            _canvas.Save();
            if (group.Transform is { } transform)
            {
                _canvas.Concat(Convert(new Matrix4x4(transform)));
            }

            Fill(color);
            var matrix = _canvas.TotalMatrix;
            var scale = MathF.Abs((matrix.ScaleX * matrix.ScaleY) - (matrix.SkewX * matrix.SkewY));
            if (_layerCount == 0 && scale * group.Size * group.Size <= LargeSize * LargeSize)
            {
                _paint.Style = SKPaintStyle.StrokeAndFill;
                _paint.StrokeWidth = 0;
            }

            if (_contrast.GetShader(color) is { } shader)
            {
                _paint.Shader = shader;
            }

            _canvas.DrawText(blob, 0, 0, _paint);
            _canvas.Restore();
        }
    }

    // The color of the inside or of the line of a shape, or null if there is none
    private PaintColor? FindPaint(DrawingItem item, string property)
    {
        var value = _engine.GetValue(item, property);
        if (value is "none")
        {
            return null;
        }

        Require(property, value.StartsWith("rgb", StringComparison.Ordinal));
        var color = ReadColor(value);
        return color.WithAlpha(color.Alpha * ReadNumber(item, $"{property}-opacity"));
    }

    private void DrawShape(DrawingItem item)
    {
        var shape = item.Shape!;
        using var path = CreatePath(shape.Path);
        if (item.Parts.HasFlag(DrawnParts.Fill) && FindPaint(item, "fill") is { } fill)
        {
            Fill(fill);
            _canvas.DrawPath(path, _paint);
        }

        Require("vector-effect", _engine.GetValue(item, "vector-effect") is "none");
        Require("paint-order", _engine.GetValue(item, "paint-order") is "normal");
        if (!item.Parts.HasFlag(DrawnParts.Stroke) || FindPaint(item, "stroke") is not { } stroke)
        {
            return;
        }

        Fill(stroke);
        _paint.Style = SKPaintStyle.Stroke;
        _paint.StrokeWidth = shape.StrokeWidth;
        _paint.StrokeMiter = ReadNumber(item, "stroke-miterlimit");
        _paint.StrokeCap = _engine.GetValue(item, "stroke-linecap") switch
        {
            "round" => SKStrokeCap.Round,
            "square" => SKStrokeCap.Square,
            _ => SKStrokeCap.Butt,
        };
        _paint.StrokeJoin = _engine.GetValue(item, "stroke-linejoin") switch
        {
            "round" => SKStrokeJoin.Round,
            "bevel" => SKStrokeJoin.Bevel,
            _ => SKStrokeJoin.Miter,
        };
        using var dashes = shape.DashLengths.IsEmpty
            ? null
            : SKPathEffect.CreateDash([.. shape.DashLengths], shape.DashOffset);
        _paint.PathEffect = dashes;
        _canvas.DrawPath(path, _paint);
        _paint.PathEffect = null;
    }

    private void StartGroup(DrawingItem item)
    {
        var group = item.Group!;
        var saveCount = _canvas.Save();
        foreach (var clip in group.Clips)
        {
            Clip(clip);
        }

        if (group.ContentTransform is { } transform)
        {
            _canvas.Concat(Convert(transform));
        }

        if (group.ClipPath is { } clipPath)
        {
            using var path = CreatePath(clipPath);
            _canvas.ClipPath(path, SKClipOperation.Intersect, true);
        }

        var needsLayer = group.IsIsolated;
        if (group.HasEffects)
        {
            foreach (var property in (string[])["filter", "backdrop-filter", "mask-image", "-webkit-mask-box-image-source", "-webkit-box-reflect"])
            {
                Require(property, _engine.GetValue(item, property) is "none");
            }

            Require("clip-path", !_engine.GetValue(item, "clip-path").StartsWith("url", StringComparison.Ordinal));
            Require("mix-blend-mode", _engine.GetValue(item, "mix-blend-mode") is "normal");
            var opacity = ReadNumber(item, "opacity");
            needsLayer = opacity < 1;
            if (needsLayer)
            {
                using var layer = new SKPaint { ColorF = new SKColorF(0, 0, 0, opacity) };
                _canvas.SaveLayer(layer);
            }
        }
        else if (needsLayer)
        {
            _canvas.SaveLayer();
        }

        if (needsLayer)
        {
            _layerCount++;
        }

        _groups.Push((saveCount, needsLayer));
    }

    private void Clip(ClipShape clip)
    {
        if (clip.Path is not null)
        {
            using var path = CreatePath(clip.Path);
            _canvas.ClipPath(path, SKClipOperation.Intersect, true);
        }
        else if (clip.CornerRadii.IsZero)
        {
            _canvas.ClipRect(Convert(clip.Bounds), SKClipOperation.Intersect, true);
        }
        else
        {
            using var shape = CreateRoundRect(clip.Bounds, clip.CornerRadii);
            _canvas.ClipRoundRect(shape, SKClipOperation.Intersect, true);
        }
    }
}
