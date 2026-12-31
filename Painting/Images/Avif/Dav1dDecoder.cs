using System;
using System.Collections.Immutable;
using HyperText.Layout.Images.Avif;
using Microsoft.Win32.SafeHandles;

namespace HyperText.Painting.Images.Avif;

// Decodes the pictures of a tile one after the other.
internal sealed unsafe class Dav1dDecoder : SafeHandleZeroOrMinusOneIsInvalid
{
    // The decoder needs more data, or it has to deliver a picture first. The systems have different
    // numbers for this.
    private static readonly int TryAgain = OperatingSystem.IsMacOS() || OperatingSystem.IsIOS()
        ? -35
        : -11;

    private readonly Dav1dLibrary _library;
    private readonly PictureTile _tile;

    private Dav1dDecoder(Dav1dLibrary library, nint decoder, PictureTile tile)
        : base(true)
    {
        _library = library;
        _tile = tile;
        SetHandle(decoder);
    }

    // The result is null if the library is missing.
    public static Dav1dDecoder? Create(PictureTile tile, long maximumPixelCount)
    {
        // Threads only help with large pictures.
        const int LargePixelCount = 500_000;
        const int MaximumThreadCount = 4;
        if (Dav1dLibrary.Current is not { } library)
        {
            return null;
        }

        var settings = library.CreateSettings();
        settings.ThreadCount = (long)tile.Width * tile.Height < LargePixelCount
            ? 1
            : Math.Min(Environment.ProcessorCount, MaximumThreadCount);
        settings.MaximumDelay = 1;
        settings.OperatingPoint = tile.OperatingPoint;
        settings.ReturnsAllLayers = tile.Layer is null
            ? 0
            : 1;
        settings.MaximumPixelCount = (uint)Math.Min(maximumPixelCount, uint.MaxValue);
        settings.LogMessage = 0;
        var decoder = library.Open(settings);
        return decoder == 0
            ? null
            : new Dav1dDecoder(library, decoder, tile);
    }

    // The result is null if the data are damaged.
    public DecodedPicture? Decode(byte[] file, int index)
    {
        Dav1dData data = default;
        if (!Fill(&data, file, _tile.Samples[index].Data))
        {
            return null;
        }

        var picture = Decode(&data);
        _library.ReleaseData(&data);
        ReceiveRest();
        return picture is null
            ? null
            : DecodedPicture.Create(picture, _tile.Width, _tile.Height);
    }

    // The next picture does not depend on the previous ones.
    public void Restart()
    {
        _library.Flush(handle);
    }

    protected override bool ReleaseHandle()
    {
        _library.Close(handle);
        return true;
    }

    private bool Fill(Dav1dData* data, byte[] file, ImmutableArray<Range> parts)
    {
        var length = 0;
        foreach (var part in parts)
        {
            length += part.GetOffsetAndLength(file.Length).Length;
        }

        var memory = _library.CreateData(data, length);
        if (memory.IsEmpty)
        {
            return false;
        }

        foreach (var part in parts)
        {
            var source = file.AsSpan(part);
            source.CopyTo(memory);
            memory = memory[source.Length..];
        }

        return true;
    }

    private PictureHandle? Decode(Dav1dData* data)
    {
        while (true)
        {
            var sendResult = data->Length > 0
                ? _library.SendData(handle, data)
                : 0;
            if (sendResult < 0 && sendResult != TryAgain)
            {
                return null;
            }

            var picture = new PictureHandle(_library);
            var result = _library.ReceivePicture(handle, picture.Picture);
            if (result == 0 && IsSelected(picture))
            {
                return picture;
            }

            picture.Dispose();
            if (result != 0 && (result != TryAgain || sendResult != 0 || data->Length == 0))
            {
                return null;
            }
        }
    }

    // Whether the picture is in the layer that the author has chosen
    private bool IsSelected(PictureHandle picture)
    {
        // The place of the number in the structure "Dav1dFrameHeader"
        const int LayerOffset = 250;
        return _tile.Layer is not { } layer || ((byte*)picture.Picture->FrameHeader)[LayerOffset] == layer;
    }

    // Other layers can still be in the decoder. They would otherwise appear in place of the next
    // picture.
    private void ReceiveRest()
    {
        var result = 0;
        while (result == 0)
        {
            using var picture = new PictureHandle(_library);
            result = _library.ReceivePicture(handle, picture.Picture);
        }
    }
}
