using Avalonia.Input;
using HyperText.Painting.Images;

namespace HyperText.Ui.Avalonia.Html;

// The mouse pointers of a control that consist of images. The system only has room for a limited
// number, so just the last two stay in memory. The control still displays the older one while it
// changes to the newer one.
internal sealed class ImageCursors
{
    private ImageCursor? _current;
    private ImageCursor? _previous;

    // Returns the same object as before if nothing has changed.
    public Cursor Find(CursorImage image, float scale)
    {
        if (_current?.Displays(image, scale) is true)
        {
            return _current.Cursor;
        }

        var next = _previous;
        if (next?.Displays(image, scale) is not true)
        {
            next?.Dispose();
            next = new ImageCursor(image, scale);
        }

        _previous = _current;
        _current = next;
        return next.Cursor;
    }

    // The control must not display any of them anymore.
    public void Clear()
    {
        _current?.Dispose();
        _previous?.Dispose();
        _current = null;
        _previous = null;
    }
}
