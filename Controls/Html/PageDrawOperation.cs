using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;

namespace HyperText.Controls.Html;

// Draws a page with Skia. Avalonia does this on a thread of its own, so everything in here stays
// the same. The only exception are the frames of animated images, which have a lock for this
// reason.
internal sealed class PageDrawOperation : ICustomDrawOperation
{
    private readonly DisplayList _page;

    // The selection and the like, on top of the page, or null
    private readonly DisplayList? _marks;

    // The caret, or null while it is not visible
    private readonly DisplayList? _caret;

    // How many pixels of the screen belong to one unit of Avalonia
    private readonly double _scaling;

    // Another number means that an animated image has another frame.
    private readonly int _animationVersion;

    public Rect Bounds { get; }

    public PageDrawOperation(Rect bounds, DisplayList page, DisplayList? marks, DisplayList? caret, double scaling, int animationVersion)
    {
        Bounds = bounds;
        _page = page;
        _marks = marks;
        _caret = caret;
        _scaling = scaling;
        _animationVersion = animationVersion;
    }

    public void Dispose()
    {
        // The lists stay alive for the next picture.
    }

    public bool HitTest(Point p)
    {
        return Bounds.Contains(p);
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return other is PageDrawOperation operation
            && operation._page == _page
            && operation._marks == _marks
            && operation._caret == _caret
            && operation.Bounds == Bounds
            && operation._scaling == _scaling
            && operation._animationVersion == _animationVersion;
    }

    public void Render(ImmediateDrawingContext context)
    {
        // Other ways to draw do not have a canvas. The page stays empty there.
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is not { } feature)
        {
            return;
        }

        using var lease = feature.Lease();
        var canvas = lease.SkCanvas;
        var saveCount = canvas.Save();
        canvas.ClipRect(new SKRect(0, 0, (float)Bounds.Width, (float)Bounds.Height));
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

        canvas.RestoreToCount(saveCount);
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
