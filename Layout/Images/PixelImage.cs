using System;
using System.Drawing;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Images;

// A file with pixels. Its size comes from its header or from the application.
internal sealed class PixelImage : SizedImage
{
    // The size of the pixels as they are in the file
    private readonly Size _originalSize;

    public Size Size { get; }

    public override bool HasPixels => true;

    // Usually, the picture is upright.
    public PixelImage(string uri, ReadOnlyMemory<byte> file, PictureSize size)
        : this(uri, file, size.Size, size.OriginalSize)
    {
    }

    private PixelImage(string uri, ReadOnlyMemory<byte> file, Size size, Size originalSize)
        : base(uri, file)
    {
        Size = size;
        _originalSize = originalSize;
    }

    public override ReplacedContent CreateContent(float density)
    {
        return new ReplacedContent(Size.Width / density, Size.Height / density, null, null, this);
    }

    public override ContentImage WithoutTurn()
    {
        return Size == _originalSize
            ? this
            : new PixelImage(Uri, File, _originalSize, _originalSize);
    }
}
