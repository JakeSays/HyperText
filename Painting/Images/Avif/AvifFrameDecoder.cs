using System;
using System.Collections.Immutable;
using System.Drawing;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Decodes the picture or the animation of an AVIF file. Skia does not support this format.
internal sealed class AvifFrameDecoder : FrameDecoder
{
    private readonly byte[] _file;
    private readonly AvifPicture _picture;
    private readonly long _maximumPixelCount;

    // The decoders of an animation, which continue with the next picture
    private Dav1dDecoder? _colorDecoder;
    private Dav1dDecoder? _alphaDecoder;
    private int _nextIndex;

    private AvifFrameDecoder(byte[] file, AvifPicture picture, long maximumPixelCount)
        : base(GetDurations(picture), picture.LoopCount, picture.FindOrigin())
    {
        _file = file;
        _picture = picture;
        _maximumPixelCount = maximumPixelCount;
    }

    // A single picture is like an animation with one frame.
    private static TimeSpan[] GetDurations(AvifPicture picture)
    {
        return picture.Durations.IsEmpty
            ? [TimeSpan.Zero]
            : [.. picture.Durations];
    }

    // The result is null if the file is damaged, or if the picture has too many pixels.
    public static AvifFrameDecoder? Create(ReadOnlySpan<byte> file, long maximumPixelCount)
    {
        if (AvifFileReader.Read(file) is not { } content)
        {
            return null;
        }

        var copy = file.ToArray();
        return PictureFinder.Find(copy, content, maximumPixelCount) is { } picture
            ? new AvifFrameDecoder(copy, picture, maximumPixelCount)
            : null;
    }

    protected override SKImage? DecodeFrame(int index)
    {
        if (index != _nextIndex)
        {
            Restart(index);
        }

        while (_nextIndex < index)
        {
            // Only the decoders need these pictures.
            using var skippedPicture = Decode(_picture.Colors, ref _colorDecoder);
            using var skippedAlpha = Decode(_picture.Alpha, ref _alphaDecoder);
            _nextIndex++;
        }

        using var picture = Decode(_picture.Colors, ref _colorDecoder);
        using var alpha = Decode(_picture.Alpha, ref _alphaDecoder);
        _nextIndex++;
        if (Durations.Length == 1)
        {
            // Nobody will need the decoders for a still picture again.
            Restart(0);
        }

        return picture is null || (alpha is null && _picture.Alpha is not null)
            ? null
            : CreateImage(picture, alpha);
    }

    // Goes back to the closest picture that does not depend on earlier ones, unless the decoder is
    // already behind it.
    private void Restart(int index)
    {
        var start = index;
        while (start > 0 && !(IsKeyFrame(_picture.Colors, start) && IsKeyFrame(_picture.Alpha, start)))
        {
            start--;
        }

        if (index > _nextIndex && start <= _nextIndex)
        {
            return;
        }

        _colorDecoder?.Dispose();
        _alphaDecoder?.Dispose();
        _colorDecoder = null;
        _alphaDecoder = null;
        _nextIndex = start;
    }

    private static bool IsKeyFrame(PictureSource? source, int index)
    {
        return source is null || source.Tiles[0].Samples[index].IsKeyFrame;
    }

    private YuvPicture? Decode(PictureSource? source, ref Dav1dDecoder? decoder)
    {
        if (source is null)
        {
            return null;
        }

        if (!source.IsSinglePicture)
        {
            return Assemble(source);
        }

        decoder ??= Dav1dDecoder.Create(source.Tiles[0], _maximumPixelCount);
        return decoder?.Decode(_file, _nextIndex);
    }

    // Decodes all tiles and puts them beside or on top of each other. The result is null if one of
    // them is damaged.
    private AssembledPicture? Assemble(PictureSource source)
    {
        AssembledPicture? result = null;
        YuvPicture? tilePicture = null;
        for (var i = 0; i < source.Tiles.Length; i++)
        {
            var tile = source.Tiles[i];

            // Some files contain the same tile many times, for example if everything is opaque.
            if (i == 0 || tile != source.Tiles[i - 1])
            {
                tilePicture?.Dispose();
                using var decoder = Dav1dDecoder.Create(tile, _maximumPixelCount);
                tilePicture = decoder?.Decode(_file, 0);
            }

            if (tilePicture is null)
            {
                return null;
            }

            result ??= CreateCanvas(source, tilePicture);
            var place = source.ColumnCount is { } columnCount
                ? new Point(i % columnCount * tile.Width, i / columnCount * tile.Height)
                : source.Places[i];
            if (!result.Add(tilePicture, place.X, place.Y))
            {
                tilePicture.Dispose();
                return null;
            }
        }

        tilePicture?.Dispose();
        return result;
    }

    private AssembledPicture CreateCanvas(PictureSource source, YuvPicture tile)
    {
        const int AlphaPlace = 3;
        var colors = FindDescription(source) ?? tile.Colors;
        var canvas = new AssembledPicture(source.Width, source.Height, tile, colors);
        if (source.Background.IsEmpty)
        {
            return canvas;
        }

        var opacity = source.Background[AlphaPlace];
        var background = source == _picture.Alpha
            ? ImmutableArray.Create(opacity, opacity, opacity)
            : source.Background;
        var samples = ColorMatrix.FindSamples(colors, tile.Depth, background);
        for (var plane = 0; plane < YuvPicture.PlaneCount; plane++)
        {
            canvas.Fill(plane, (ushort)samples[plane]);
        }

        return canvas;
    }

    // The description of the samples in the file, or null
    private ColorDescription? FindDescription(PictureSource source)
    {
        if (source == _picture.Colors)
        {
            return _picture.ColorDescription;
        }

        return source == _picture.GainMap?.Source
            ? _picture.GainMap.ColorDescription
            : null;
    }

    private YuvPicture? DecodeGainMap()
    {
        if (_picture.GainMap?.Source is not { } source)
        {
            return null;
        }

        if (!source.IsSinglePicture)
        {
            return Assemble(source);
        }

        using var decoder = Dav1dDecoder.Create(source.Tiles[0], _maximumPixelCount);
        return decoder?.Decode(_file, 0);
    }

    // Chooses how to adapt the light to the screen. The result is null for pictures that are not
    // brighter than white.
    private LightConverter? CreateLightConverter(YuvPicture picture, YuvPicture? gainPicture, ColorDescription colors, SKColorSpace? profile)
    {
        if (_picture.GainMap is { } gainMap
            && gainPicture is not null
            && PictureRows.Create(gainPicture, FindDescription(gainMap.Source) ?? gainPicture.Colors) is { } rows)
        {
            var reader = profile is null
                ? new LightReader(colors)
                : new LightReader(profile);
            var basePrimaries = profile?.ToColorSpaceXyz() ?? PictureColorSpace.FindPrimaries(colors.Primaries);
            var primaries = gainMap.Map.UsesBaseColors
                ? basePrimaries
                : FindPrimaries(gainMap.OtherProperties) ?? basePrimaries;
            return new GainMapColors(gainMap.Map, reader, new ScaledRows(rows, picture.Width, picture.Height), picture.Width, primaries);
        }

        return profile is null
            ? BrightColors.Create(colors, _picture.PeakBrightness)
            : null;
    }

    private SKColorSpaceXyz? FindPrimaries(ItemProperties properties)
    {
        if (properties.ColorProfile is { } place)
        {
            using var profile = PictureColorSpace.ReadProfile(_file.AsSpan(place));
            return profile?.ToColorSpaceXyz();
        }

        return properties.Colors is null or { Primaries: ColorPrimaries.Unspecified }
            ? null
            : PictureColorSpace.FindPrimaries(properties.Colors.Primaries);
    }

    // If the file and the coded picture contradict each other, the file wins. But in animations,
    // Chrome only uses it for red, green and blue, and not for the brightness and the two color
    // samples.
    private ColorDescription FindColors(YuvPicture picture)
    {
        if (_picture.ColorDescription is not { } colors)
        {
            return picture.Colors;
        }

        return _picture.Durations.IsEmpty
            ? colors
            : new ColorDescription(colors.Primaries, colors.Transfer, picture.Colors.Matrix, picture.Colors.IsFullRange);
    }

    private SKImage? CreateImage(YuvPicture picture, YuvPicture? alpha)
    {
        if (alpha is not null && (alpha.Width != picture.Width || alpha.Height != picture.Height))
        {
            return null;
        }

        // A color profile is more exact than the numbers. If it is damaged, the numbers count.
        var colors = FindColors(picture);
        using var profileSpace = _picture.ColorProfile is { } place
            ? PictureColorSpace.ReadProfile(_file.AsSpan(place))
            : null;
        using var gainPicture = DecodeGainMap();
        var lightConverter = CreateLightConverter(picture, gainPicture, colors, profileSpace);
        using var usualSpace = SKColorSpace.CreateSrgb();
        using var numberSpace = lightConverter is null
            ? PictureColorSpace.Create(colors)
            : null;
        var usedSpace = lightConverter is null
            ? profileSpace ?? numberSpace ?? usualSpace
            : usualSpace;
        using var bitmap = PictureConverter.Convert(
            picture,
            alpha,
            _picture.IsPremultiplied,
            colors,
            lightConverter,
            usedSpace);
        if (bitmap is null)
        {
            return null;
        }

        // Everything else expects the usual colors.
        var format = new SKImageInfo(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Premul, usualSpace);
        using var result = new SKBitmap(format);
        using var pixels = bitmap.PeekPixels();
        if (!pixels.ReadPixels(format, result.GetPixels(), result.RowBytes))
        {
            return null;
        }

        return PictureTransformer.CreateImage(result, _picture.Transformations);
    }
}
