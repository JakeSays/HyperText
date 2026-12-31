using System.Collections.Immutable;

namespace HyperText.Layout.Images.Avif;

// Describes how to turn a picture into the one for another kind of screen. A second picture
// contains the numbers for the pixels. The format is that of the standard ISO 21496-1.
internal sealed class GainMap
{
    // The brightest light for which the author made the main picture and the other variant, as the
    // logarithm to the base 2. White is 0.
    private readonly float _baseBrightness;
    private readonly float _otherBrightness;

    // Whether the author made the main picture for brighter screens. A usual screen only needs the
    // other variant in this case.
    public bool HasBrightBase => _baseBrightness > _otherBrightness;

    // Whether the calculation uses the primary colors of the main picture, and not those of the
    // other variant
    public bool UsesBaseColors { get; }

    // For red, green and blue
    public ImmutableArray<GainMapChannel> Channels { get; }

    private GainMap(float baseBrightness, float otherBrightness, bool usesBaseColors, ImmutableArray<GainMapChannel> channels)
    {
        _baseBrightness = baseBrightness;
        _otherBrightness = otherBrightness;
        UsesBaseColors = usesBaseColors;
        Channels = channels;
    }

    // The data start after the version of the item. The result is null if they are damaged, or if
    // they need a newer program.
    public static GainMap? Read(BoxReader reader)
    {
        const int ReservedBits = 6;
        reader.SkipReserved(sizeof(ushort));

        // The version of the author's program
        reader.Skip(sizeof(ushort));
        var hasColors = reader.ReadFlag();
        var usesBaseColors = reader.ReadFlag();
        reader.ReadBits(ReservedBits);
        var baseBrightness = reader.ReadFraction(false);
        var otherBrightness = reader.ReadFraction(false);
        var red = new GainMapChannel(ref reader);
        var green = hasColors
            ? new GainMapChannel(ref reader)
            : red;
        var blue = hasColors
            ? new GainMapChannel(ref reader)
            : red;
        return reader.IsDamaged
            ? null
            : new GainMap(baseBrightness, otherBrightness, usesBaseColors, [red, green, blue]);
    }
}
