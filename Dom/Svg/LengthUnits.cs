using System;
using System.Collections.Frozen;
using System.Collections.Generic;

namespace HyperText.Dom.Svg;

// The texts and sizes of the units.
internal static class LengthUnits
{
    private const double PixelsPerInch = 96;
    private const double PointsPerInch = 72;
    private const double PicasPerInch = 6;
    private const double CentimetersPerInch = 2.54;
    private const double MillimetersPerCentimeter = 10;
    private const double QuartersPerMillimeter = 4;

    private static readonly FrozenDictionary<string, LengthUnit> Units = new Dictionary<string, LengthUnit>
    {
        [""] = LengthUnit.None,
        ["%"] = LengthUnit.Percentage,
        ["px"] = LengthUnit.Pixel,
        ["cm"] = LengthUnit.Centimeter,
        ["mm"] = LengthUnit.Millimeter,
        ["q"] = LengthUnit.QuarterMillimeter,
        ["in"] = LengthUnit.Inch,
        ["pt"] = LengthUnit.Point,
        ["pc"] = LengthUnit.Pica,
        ["em"] = LengthUnit.Em,
        ["rem"] = LengthUnit.RootEm,
        ["ex"] = LengthUnit.Ex,
        ["rex"] = LengthUnit.RootEx,
        ["cap"] = LengthUnit.CapitalHeight,
        ["rcap"] = LengthUnit.RootCapitalHeight,
        ["ch"] = LengthUnit.CharacterWidth,
        ["rch"] = LengthUnit.RootCharacterWidth,
        ["ic"] = LengthUnit.IdeographWidth,
        ["ric"] = LengthUnit.RootIdeographWidth,
        ["lh"] = LengthUnit.LineHeight,
        ["rlh"] = LengthUnit.RootLineHeight,
        ["vw"] = LengthUnit.ViewportWidth,
        ["vh"] = LengthUnit.ViewportHeight,
        ["vi"] = LengthUnit.ViewportInlineSize,
        ["vb"] = LengthUnit.ViewportBlockSize,
        ["vmin"] = LengthUnit.ViewportMinimum,
        ["vmax"] = LengthUnit.ViewportMaximum,
        ["svw"] = LengthUnit.SmallViewportWidth,
        ["svh"] = LengthUnit.SmallViewportHeight,
        ["svi"] = LengthUnit.SmallViewportInlineSize,
        ["svb"] = LengthUnit.SmallViewportBlockSize,
        ["svmin"] = LengthUnit.SmallViewportMinimum,
        ["svmax"] = LengthUnit.SmallViewportMaximum,
        ["lvw"] = LengthUnit.LargeViewportWidth,
        ["lvh"] = LengthUnit.LargeViewportHeight,
        ["lvi"] = LengthUnit.LargeViewportInlineSize,
        ["lvb"] = LengthUnit.LargeViewportBlockSize,
        ["lvmin"] = LengthUnit.LargeViewportMinimum,
        ["lvmax"] = LengthUnit.LargeViewportMaximum,
        ["dvw"] = LengthUnit.DynamicViewportWidth,
        ["dvh"] = LengthUnit.DynamicViewportHeight,
        ["dvi"] = LengthUnit.DynamicViewportInlineSize,
        ["dvb"] = LengthUnit.DynamicViewportBlockSize,
        ["dvmin"] = LengthUnit.DynamicViewportMinimum,
        ["dvmax"] = LengthUnit.DynamicViewportMaximum,
        ["cqw"] = LengthUnit.ContainerWidth,
        ["cqh"] = LengthUnit.ContainerHeight,
        ["cqi"] = LengthUnit.ContainerInlineSize,
        ["cqb"] = LengthUnit.ContainerBlockSize,
        ["cqmin"] = LengthUnit.ContainerMinimum,
        ["cqmax"] = LengthUnit.ContainerMaximum,
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenDictionary<LengthUnit, string> Texts = Units.ToFrozenDictionary(entry => entry.Value, entry => entry.Key);

    // The letters can be uppercase or lowercase.
    public static LengthUnit? Find(ReadOnlySpan<char> text)
    {
        return Units.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(text, out var unit)
            ? unit
            : null;
    }

    public static string GetText(LengthUnit unit)
    {
        return Texts.TryGetValue(unit, out var text)
            ? text
            : throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined.");
    }

    // The result is null for a unit whose size depends on something else.
    public static double? GetPixelCount(LengthUnit unit)
    {
        return unit switch
        {
            LengthUnit.None or LengthUnit.Pixel => 1,
            LengthUnit.Inch => PixelsPerInch,
            LengthUnit.Centimeter => PixelsPerInch / CentimetersPerInch,
            LengthUnit.Millimeter => PixelsPerInch / CentimetersPerInch / MillimetersPerCentimeter,
            LengthUnit.QuarterMillimeter => PixelsPerInch / CentimetersPerInch / MillimetersPerCentimeter / QuartersPerMillimeter,
            LengthUnit.Point => PixelsPerInch / PointsPerInch,
            LengthUnit.Pica => PixelsPerInch / PicasPerInch,
            _ => null,
        };
    }
}
