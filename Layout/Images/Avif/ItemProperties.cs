using System;
using System.Collections.Immutable;
using System.Drawing;

namespace HyperText.Layout.Images.Avif;

// The properties of an item or a track in an AVIF file. If a file contains a property twice, the
// first one counts.
internal sealed class ItemProperties
{
    private const int LargestRotation = 3;
    private const int LargestOperatingPoint = 31;

    // The places of the first row and column for each number of quarter turns against the clock
    private static readonly ImmutableArray<PixelOrigin> Rotations =
    [
        PixelOrigin.TopLeft,
        PixelOrigin.LeftBottom,
        PixelOrigin.BottomRight,
        PixelOrigin.RightTop,
    ];

    // The same with top and bottom exchanged after the rotation
    private static readonly ImmutableArray<PixelOrigin> VerticalMirrors =
    [
        PixelOrigin.BottomLeft,
        PixelOrigin.LeftTop,
        PixelOrigin.TopRight,
        PixelOrigin.RightBottom,
    ];

    // The same with left and right exchanged after the rotation
    private static readonly ImmutableArray<PixelOrigin> HorizontalMirrors =
    [
        PixelOrigin.TopRight,
        PixelOrigin.RightBottom,
        PixelOrigin.BottomLeft,
        PixelOrigin.LeftTop,
    ];

    // Or 0 if the size is unknown
    public int Width { get; private set; }

    public int Height { get; private set; }

    // How the samples of the picture are stored, or null if the item is not a coded picture
    public PixelLayout? Layout { get; private set; }

    public ColorDescription? Colors { get; private set; }

    // The place of an ICC profile in the file, or null if the colors do not have one
    public Range? ColorProfile { get; private set; }

    // The brightest light in the picture, in candela per square meter, or 0 if it is unknown
    public int PeakBrightness { get; private set; }

    public CleanAperture? Aperture { get; private set; }

    // The number of quarter turns against the clock
    public int Rotation { get; private set; }

    // 0 exchanges top and bottom, 1 exchanges left and right, and null does not change the picture.
    public int? MirrorAxis { get; private set; }

    // Which variant of the coded picture to use, for example with fewer layers
    public int OperatingPoint { get; private set; }

    // The number of the layer to display, or null for the best one
    public int? Layer { get; private set; }

    // The lengths of the layers except for the last one, as far as the file contains them
    public ImmutableArray<int> LayerSizes { get; private set; } = [];

    // Whether the item only has additional data for another one, and whether these data are its
    // transparency
    public bool IsAuxiliary { get; private set; }

    public bool IsAlpha { get; private set; }

    public bool HasTransformation => Aperture is not null || Rotation != 0 || MirrorAxis is not null;

    // Where the first row and the first column belong after the rotation and the mirror
    public PixelOrigin Origin
    {
        get
        {
            var origins = MirrorAxis switch
            {
                null => Rotations,
                0 => VerticalMirrors,
                _ => HorizontalMirrors,
            };
            return origins[Rotation];
        }
    }

    // The properties that a small picture has in its header
    public static ItemProperties Create(
        Size size,
        PixelLayout layout,
        ColorDescription colors,
        Range? colorProfile,
        int peakBrightness,
        PixelOrigin orientation)
    {
        const int UpsideDown = 2;
        const int ThreeQuarters = 3;
        return new ItemProperties
        {
            Width = size.Width,
            Height = size.Height,
            Layout = layout,
            Colors = colors,
            ColorProfile = colorProfile,
            PeakBrightness = peakBrightness,
            Rotation = orientation switch
            {
                PixelOrigin.BottomRight => UpsideDown,
                PixelOrigin.LeftTop or PixelOrigin.RightBottom or PixelOrigin.LeftBottom => 1,
                PixelOrigin.RightTop => ThreeQuarters,
                PixelOrigin.TopLeft or PixelOrigin.TopRight or PixelOrigin.BottomLeft => 0,
                _ => throw new ArgumentOutOfRangeException(nameof(orientation), orientation, "The direction is not defined."),
            },
            MirrorAxis = orientation switch
            {
                PixelOrigin.TopRight or PixelOrigin.RightBottom => 1,
                PixelOrigin.BottomLeft or PixelOrigin.LeftTop => 0,
                _ => null,
            },
        };
    }

    public static ItemProperties CreateAlpha(Size size)
    {
        return new ItemProperties
        {
            Width = size.Width,
            Height = size.Height,
            Layout = PixelLayout.Gray,
            IsAuxiliary = true,
            IsAlpha = true,
        };
    }

    // The properties of the variant that a gain map creates
    public static ItemProperties CreateVariant(Size size, ColorDescription? colors, Range? colorProfile)
    {
        return new ItemProperties
        {
            Width = size.Width,
            Height = size.Height,
            Colors = colors,
            ColorProfile = colorProfile,
        };
    }

    public static bool IsKnown(FourCharacterCode type)
    {
        return type is FourCharacterCode.Size
            or FourCharacterCode.PixelInformation
            or FourCharacterCode.CodecConfiguration
            or FourCharacterCode.Color
            or FourCharacterCode.AspectRatio
            or FourCharacterCode.ItemAuxiliaryType
            or FourCharacterCode.TrackAuxiliaryType
            or FourCharacterCode.CleanAperture
            or FourCharacterCode.Rotation
            or FourCharacterCode.Mirror
            or FourCharacterCode.OperatingPoint
            or FourCharacterCode.LayerSelector
            or FourCharacterCode.LayerSizes
            or FourCharacterCode.LightLevel;
    }

    // Reads the box of a known property. The result is false if the box is damaged.
    public bool Add(FourCharacterCode type, BoxReader reader)
    {
        switch (type)
        {
            case FourCharacterCode.Size:
                AddSize(ref reader);
                break;
            case FourCharacterCode.CodecConfiguration:
                Layout ??= ReadLayout(ref reader);
                break;
            case FourCharacterCode.Color:
                AddColor(ref reader);
                break;
            case FourCharacterCode.ItemAuxiliaryType:
            case FourCharacterCode.TrackAuxiliaryType:
                reader.ReadFirstVersion();
                IsAuxiliary = true;
                IsAlpha = reader.StartsWith("urn:mpeg:mpegB:cicp:systems:auxiliary:alpha\0"u8) || reader.StartsWith("urn:mpeg:hevc:2015:auxid:1\0"u8);
                break;
            case FourCharacterCode.CleanAperture:
                Aperture ??= new CleanAperture(ref reader);
                break;
            case FourCharacterCode.Rotation:
                Rotation = reader.ReadByte() & LargestRotation;
                break;
            case FourCharacterCode.Mirror:
                MirrorAxis ??= reader.ReadByte() & 1;
                break;
            case FourCharacterCode.OperatingPoint:
                OperatingPoint = reader.ReadByte();
                reader.RejectIf(OperatingPoint > LargestOperatingPoint);
                break;
            case FourCharacterCode.LayerSelector:
                AddLayer(ref reader);
                break;
            case FourCharacterCode.LayerSizes:
                AddLayerSizes(ref reader);
                break;
            case FourCharacterCode.LightLevel:
                PeakBrightness = reader.ReadUInt16();
                break;
            case FourCharacterCode.PixelInformation:
            case FourCharacterCode.AspectRatio:
                // The picture itself also contains the number of bits, and browsers ignore the
                // rest.
                break;
            default:
                throw new InvalidOperationException($"The property {type} is not known.");
        }

        return !reader.IsDamaged;
    }

    private static PixelLayout? ReadLayout(ref BoxReader reader)
    {
        const uint MarkerAndVersion = 0x81;
        const int DepthBits = 3;
        reader.RejectIf(reader.ReadByte() != MarkerAndVersion);

        // The profile and the level
        reader.Skip(1);

        // The picture itself also contains the number of bits for each sample.
        reader.ReadBits(DepthBits);
        var isGray = reader.ReadFlag();
        var hasHalfWidth = reader.ReadFlag();
        var hasHalfHeight = reader.ReadFlag();
        if (reader.IsDamaged)
        {
            return null;
        }

        if (isGray)
        {
            return PixelLayout.Gray;
        }

        if (!hasHalfWidth)
        {
            return PixelLayout.FullSize;
        }

        return hasHalfHeight
            ? PixelLayout.HalfSize
            : PixelLayout.HalfWidth;
    }

    private void AddSize(ref BoxReader reader)
    {
        reader.ReadFirstVersion();
        var width = reader.ReadUInt32();
        var height = reader.ReadUInt32();
        if (width is 0 or > int.MaxValue || height is 0 or > int.MaxValue)
        {
            reader.Reject();
        }
        else if (Width == 0)
        {
            Width = (int)width;
            Height = (int)height;
        }
    }

    private void AddColor(ref BoxReader reader)
    {
        var type = reader.ReadCode();
        if (type is FourCharacterCode.ColorProfile or FourCharacterCode.RestrictedColorProfile)
        {
            ColorProfile ??= reader.Position..(reader.Position + reader.RemainingLength);
        }
        else if (type is FourCharacterCode.ColorNumbers)
        {
            Colors ??= new ColorDescription(
                (ColorPrimaries)reader.ReadUInt16(),
                (TransferCharacteristics)reader.ReadUInt16(),
                (MatrixCoefficients)reader.ReadUInt16(),
                reader.ReadFlag());
        }
    }

    private void AddLayer(ref BoxReader reader)
    {
        const int AllLayers = 0xFFFF;
        const int MaximumLayerCount = 4;
        var layer = reader.ReadUInt16();
        if (layer != AllLayers)
        {
            reader.RejectIf(layer >= MaximumLayerCount);
            Layer ??= layer;
        }
    }

    private void AddLayerSizes(ref BoxReader reader)
    {
        const int ReservedBits = 7;
        const int SizeCount = 3;
        reader.ReadBits(ReservedBits);
        var size = reader.ReadFlag()
            ? sizeof(uint)
            : sizeof(ushort);
        var sizes = ImmutableArray.CreateBuilder<int>(SizeCount);
        for (var i = 0; i < SizeCount; i++)
        {
            var length = reader.ReadNumber(size);
            reader.RejectIf(length > int.MaxValue);
            sizes.Add((int)length);
        }

        if (!reader.IsDamaged)
        {
            LayerSizes = sizes.MoveToImmutable();
        }
    }
}
