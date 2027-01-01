using System;
using System.Collections.Immutable;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Ui.Common.Geometry;
using SkiaSharp;

namespace HyperText.Ui.Common.Html;

// Everything that the user sees at a moment. It never changes, because some toolkits draw on a
// thread of their own. The only exception are the frames of animated images, which have a lock for
// this reason.
internal sealed class PagePicture : IEquatable<PagePicture>
{
    private static readonly SKColor OutlineColor = new(0x1E, 0x90, 0xFF);

    private readonly DisplayList _page;

    // The selection and the like, on top of the page, or null
    private readonly DisplayList? _marks;

    // The caret, or null while it is not visible
    private readonly DisplayList? _caret;

    private readonly ImmutableArray<PageOutline> _outlines;

    // How many pixels of the screen belong to one unit of the toolkit
    private readonly double _scaling;

    // Another number means that an animated image has another frame.
    private readonly int _animationVersion;

    public PagePicture(DisplayList page, DisplayList? marks, DisplayList? caret, ImmutableArray<PageOutline> outlines, double scaling, int animationVersion)
    {
        _page = page;
        _marks = marks;
        _caret = caret;
        _outlines = outlines;
        _scaling = scaling;
        _animationVersion = animationVersion;
    }

    public bool Equals(PagePicture? other)
    {
        return other is not null
            && other._page == _page
            && other._marks == _marks
            && other._caret == _caret
            && other._scaling == _scaling
            && other._animationVersion == _animationVersion
            && other._outlines.AsSpan().SequenceEqual(_outlines.AsSpan());
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PagePicture);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_page, _marks, _caret, _scaling, _animationVersion);
    }

    // Draws the picture on a canvas whose origin is the upper left corner of the control, in the
    // units of the toolkit.
    public void Draw(SKCanvas canvas, ViewSize size)
    {
        var saveCount = canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, (float)size.Width, (float)size.Height));
        var innerSaveCount = canvas.Save();
        UsePixels(canvas);
        SkiaPainter.Draw(canvas, _page);
        if (_marks is not null)
        {
            SkiaPainter.Draw(canvas, _marks);
        }

        if (_caret is not null)
        {
            SkiaPainter.Draw(canvas, _caret);
        }

        canvas.RestoreToCount(innerSaveCount);
        DrawOutlines(canvas);
        canvas.RestoreToCount(saveCount);
    }

    private void DrawOutlines(SKCanvas canvas)
    {
        if (_outlines.IsEmpty)
        {
            return;
        }

        using var inside = new SKPaint { Color = SKColors.White, IsAntialias = true };
        using var line = new SKPaint { Color = OutlineColor, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        foreach (var outline in _outlines)
        {
            var area = outline.Area;
            var rect = new SKRect((float)area.Left, (float)area.Top, (float)area.Right, (float)area.Bottom);
            if (area.Width == 0)
            {
                canvas.DrawLine(rect.Left, rect.Top, rect.Left, rect.Bottom, line);
                continue;
            }

            if (outline.IsFilled)
            {
                canvas.DrawRect(rect, inside);
            }

            canvas.DrawRect(rect, line);
        }
    }

    // The page is already in pixels of the screen. If it also starts at a whole pixel, all lines
    // and letters are sharp.
    private void UsePixels(SKCanvas canvas)
    {
        const float Tolerance = 0.001f;
        var matrix = canvas.TotalMatrix;
        var isPlain = matrix.SkewX == 0
            && matrix.SkewY == 0
            && Math.Abs(matrix.ScaleX - _scaling) < Tolerance
            && Math.Abs(matrix.ScaleY - _scaling) < Tolerance;
        if (isPlain)
        {
            canvas.SetMatrix(SKMatrix.CreateTranslation(MathF.Round(matrix.TransX), MathF.Round(matrix.TransY)));
            return;
        }

        var factor = (float)(1 / _scaling);
        canvas.Scale(factor, factor);
    }
}
