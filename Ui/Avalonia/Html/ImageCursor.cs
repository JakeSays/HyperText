using System;
using System.IO;
using Avalonia;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using HyperText.Painting.Images;

namespace HyperText.Ui.Avalonia.Html;

// An image that the system displays as the mouse pointer
internal sealed class ImageCursor : IDisposable
{
    private readonly CursorImage _image;
    private readonly float _scale;

    public Cursor Cursor { get; }

    // The scale is the number of pixels that the system gets for each unit of Avalonia.
    public ImageCursor(CursorImage image, float scale)
    {
        _image = image;
        _scale = scale;
        using var file = new MemoryStream(image.CreatePng(scale));
        var hotspot = image.FindHotspot(scale);
        Cursor = new Cursor(new Bitmap(file), new PixelPoint(hotspot.X, hotspot.Y));
    }

    public bool Displays(CursorImage image, float scale)
    {
        return scale == _scale && image.Equals(_image);
    }

    // The control has to display another pointer already.
    public void Dispose()
    {
        Cursor.Dispose();
    }
}
