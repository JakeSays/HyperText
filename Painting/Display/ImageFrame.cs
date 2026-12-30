using System.Threading;
using SkiaSharp;

namespace HyperText.Painting.Display;

// The pixels that an image shows at the moment. They stay valid until the caller disposes this object, even if another thread already
// continues with the next frame.
internal readonly ref struct ImageFrame
{
    private readonly Lock? _lock;

    public SKImage Pixels { get; }

    // The current thread already holds the lock. It is null for an image that never changes.
    public ImageFrame(SKImage pixels, Lock? heldLock)
    {
        Pixels = pixels;
        _lock = heldLock;
    }

    public void Dispose()
    {
        _lock?.Exit();
    }
}
