using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;

namespace HyperText.Ui.Avalonia.Printing;

// Draws the content of a printed page with Skia. Avalonia does this on a thread of its own.
internal sealed class PagePreviewOperation : ICustomDrawOperation
{
    private readonly DisplayList _page;
    private readonly double _zoom;

    // The place of the paper in the preview
    public Rect Bounds { get; }

    public PagePreviewOperation(Rect bounds, DisplayList page, double zoom)
    {
        Bounds = bounds;
        _page = page;
        _zoom = zoom;
    }

    public void Dispose()
    {
        // The list stays alive for the next picture.
    }

    public bool HitTest(Point p)
    {
        return Bounds.Contains(p);
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return other is PagePreviewOperation operation
            && operation._page == _page
            && operation._zoom == _zoom
            && operation.Bounds == Bounds;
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
        var area = new SKRect((float)Bounds.Left, (float)Bounds.Top, (float)Bounds.Right, (float)Bounds.Bottom);
        if (canvas.QuickReject(area))
        {
            return;
        }

        var saveCount = canvas.Save();
        canvas.ClipRect(area);
        canvas.Translate(area.Left, area.Top);
        canvas.Scale((float)_zoom);
        SkiaPainter.Draw(canvas, _page);
        canvas.RestoreToCount(saveCount);
    }
}
