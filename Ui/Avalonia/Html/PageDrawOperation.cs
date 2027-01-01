using Avalonia;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Avalonia.Html;

// Draws the picture of a page. Avalonia does this on a thread of its own.
internal sealed class PageDrawOperation : ICustomDrawOperation
{
    private readonly PagePicture _picture;

    public Rect Bounds { get; }

    public PageDrawOperation(Rect bounds, PagePicture picture)
    {
        Bounds = bounds;
        _picture = picture;
    }

    public void Dispose()
    {
        // The parts of the picture stay alive for the next one.
    }

    public bool HitTest(Point p)
    {
        return Bounds.Contains(p);
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return other is PageDrawOperation operation && operation.Bounds == Bounds && operation._picture.Equals(_picture);
    }

    public void Render(ImmediateDrawingContext context)
    {
        // Other ways to draw do not have a canvas. The page stays empty there.
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is { } feature)
        {
            using var lease = feature.Lease();
            _picture.Draw(lease.SkCanvas, new ViewSize(Bounds.Width, Bounds.Height));
        }
    }
}
