using System;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// A picture in the memory of the native decoder
internal sealed unsafe class DecodedPicture : YuvPicture
{
    private const int SmallDepth = 8;

    private readonly PictureHandle _handle;

    // The size of the coded picture. The file can contain a smaller size, and then only this part
    // is visible.
    private readonly int _codedWidth;
    private readonly int _codedHeight;

    private DecodedPicture(PictureHandle handle, int width, int height, ColorDescription colors)
        : base(width, height, handle.Picture->Depth, (PixelLayout)handle.Picture->Layout, colors)
    {
        _handle = handle;
        _codedWidth = handle.Picture->Width;
        _codedHeight = handle.Picture->Height;
    }

    // The result is null if the picture is smaller than the size in the file. This object is the
    // owner of the handle from now on.
    public static DecodedPicture? Create(PictureHandle handle, int width, int height)
    {
        if (handle.Picture->Width < width || handle.Picture->Height < height)
        {
            handle.Dispose();
            return null;
        }

        return new DecodedPicture(handle, width, height, ReadColors(handle.Picture->SequenceHeader));
    }

    public override void CopyRow(int plane, int row, Span<ushort> target)
    {
        var picture = _handle.Picture;
        var (start, stride) = plane switch
        {
            0 => (picture->Brightness, picture->BrightnessStride),
            1 => (picture->FirstColor, picture->ColorStride),
            2 => (picture->SecondColor, picture->ColorStride),
            _ => throw new ArgumentOutOfRangeException(nameof(plane), plane, "There are only three planes."),
        };
        var width = GetPlaneWidth(plane);
        var codedWidth = GetCodedLength(_codedWidth, width != Width);
        var codedHeight = GetCodedLength(_codedHeight, GetPlaneHeight(plane) != Height);
        var codedRow = FindPlace(row, GetPlaneHeight(plane), codedHeight);
        var samples = (byte*)start + (codedRow * stride);
        if (Depth > SmallDepth)
        {
            CopySamples(new ReadOnlySpan<ushort>(samples, codedWidth), target[..width]);
        }
        else
        {
            CopySamples(new ReadOnlySpan<byte>(samples, codedWidth), target[..width]);
        }

        GC.KeepAlive(_handle);
    }

    public override void Dispose()
    {
        _handle.Dispose();
    }

    private static ColorDescription ReadColors(nint sequenceHeader)
    {
        // The places of the numbers in the structure "Dav1dSequenceHeader"
        const int PrimariesOffset = 16;
        const int TransferOffset = 20;
        const int MatrixOffset = 24;
        const int RangeOffset = 33;
        var header = (byte*)sequenceHeader;
        return new ColorDescription(
            (ColorPrimaries)(*(int*)(header + PrimariesOffset)),
            (TransferCharacteristics)(*(int*)(header + TransferOffset)),
            (MatrixCoefficients)(*(int*)(header + MatrixOffset)),
            header[RangeOffset] != 0);
    }

    private static int GetCodedLength(int length, bool isHalf)
    {
        return isHalf
            ? (length + 1) / 2
            : length;
    }

    // Chooses the closest sample if the coded picture is larger.
    private static int FindPlace(int place, int length, int codedLength)
    {
        return length == codedLength
            ? place
            : (int)((((2L * place) + 1) * codedLength) / (2L * length));
    }

    private static void CopySamples(ReadOnlySpan<ushort> source, Span<ushort> target)
    {
        if (source.Length == target.Length)
        {
            source.CopyTo(target);
            return;
        }

        for (var i = 0; i < target.Length; i++)
        {
            target[i] = source[FindPlace(i, target.Length, source.Length)];
        }
    }

    private static void CopySamples(ReadOnlySpan<byte> source, Span<ushort> target)
    {
        if (source.Length != target.Length)
        {
            for (var i = 0; i < target.Length; i++)
            {
                target[i] = source[FindPlace(i, target.Length, source.Length)];
            }

            return;
        }

        for (var i = 0; i < target.Length; i++)
        {
            target[i] = source[i];
        }
    }
}
