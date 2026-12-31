using System;
using HyperText.Css.Math;

namespace HyperText.Css.Syntax;

// Finds a unit by its name, and converts between units of the same kind.
internal static class CssUnits
{
    private const int MaximumLength = 5;

    private const double PixelsPerInch = 96;
    private const double PixelsPerCentimeter = PixelsPerInch / 2.54;
    private const double PixelsPerMillimeter = PixelsPerCentimeter / 10;
    private const double PixelsPerQuarterMillimeter = PixelsPerCentimeter / 40;
    private const double PixelsPerPoint = PixelsPerInch / 72;
    private const double PixelsPerPica = PixelsPerInch / 6;
    private const double DegreesPerRadian = 180 / double.Pi;
    private const double DegreesPerGradian = 0.9;
    private const double DegreesPerTurn = 360;

    public static bool IsLength(CssUnit unit)
    {
        return unit is >= CssUnit.Em and <= CssUnit.ContainerMaximum;
    }

    // Whether the size of the unit depends on something else, such as a font or the window.
    public static bool IsRelative(CssUnit unit)
    {
        return unit is CssUnit.Percentage
            or (>= CssUnit.Em and <= CssUnit.Rlh)
            or (>= CssUnit.ViewportWidth and <= CssUnit.ContainerMaximum);
    }

    // Whether the unit has the same size in the whole document. A percentage counts as such,
    // because it stays as it is.
    public static bool IsIndependent(CssUnit unit)
    {
        return unit is not ((>= CssUnit.Em and <= CssUnit.Rlh) or (>= CssUnit.ContainerWidth and <= CssUnit.ContainerMaximum));
    }

    // What a calculation with the unit results in. Calculations with "fr" are not possible.
    public static CssMathCategory GetCategory(CssUnit unit)
    {
        return unit switch
        {
            CssUnit.Number or CssUnit.Integer => CssMathCategory.Number,
            CssUnit.Percentage => CssMathCategory.Percentage,
            CssUnit.QuirkyEm or CssUnit.Fraction or CssUnit.Unknown => CssMathCategory.Other,
            >= CssUnit.Em and <= CssUnit.ContainerMaximum => CssMathCategory.Length,
            >= CssUnit.Degree and <= CssUnit.Turn => CssMathCategory.Angle,
            CssUnit.Millisecond or CssUnit.Second => CssMathCategory.Time,
            CssUnit.Hertz or CssUnit.Kilohertz => CssMathCategory.Frequency,
            >= CssUnit.DotsPerPixel and <= CssUnit.DotsPerCentimeter => CssMathCategory.Resolution,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined."),
        };
    }

    // The unit that others of the same kind can be converted to. The result is "Unknown" for
    // relative units.
    public static CssUnit GetCanonicalUnit(CssUnit unit)
    {
        return IsRelative(unit)
            ? CssUnit.Unknown
            : GetCanonicalUnit(GetCategory(unit));
    }

    public static CssUnit GetCanonicalUnit(CssMathCategory category)
    {
        return category switch
        {
            CssMathCategory.Number => CssUnit.Number,
            CssMathCategory.Length => CssUnit.Pixel,
            CssMathCategory.Angle => CssUnit.Degree,
            CssMathCategory.Time => CssUnit.Second,
            CssMathCategory.Frequency => CssUnit.Hertz,
            CssMathCategory.Resolution => CssUnit.DotsPerPixel,
            CssMathCategory.Percentage or
            CssMathCategory.LengthPercentage or
            CssMathCategory.AnglePercentage or
            CssMathCategory.Intermediate or
            CssMathCategory.Identifier or
            CssMathCategory.Other => CssUnit.Unknown,
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "The category is not defined."),
        };
    }

    // How many canonical units the unit has. The factor is 1 for a relative unit.
    public static double GetCanonicalFactor(CssUnit unit)
    {
        return unit switch
        {
            CssUnit.Centimeter => PixelsPerCentimeter,
            CssUnit.Millimeter => PixelsPerMillimeter,
            CssUnit.QuarterMillimeter => PixelsPerQuarterMillimeter,
            CssUnit.Inch => PixelsPerInch,
            CssUnit.Point => PixelsPerPoint,
            CssUnit.Pica => PixelsPerPica,
            CssUnit.Radian => DegreesPerRadian,
            CssUnit.Gradian => DegreesPerGradian,
            CssUnit.Turn => DegreesPerTurn,
            CssUnit.Millisecond => 0.001,
            CssUnit.Kilohertz => 1000,
            CssUnit.DotsPerInch => 1 / PixelsPerInch,
            CssUnit.DotsPerCentimeter => 1 / PixelsPerCentimeter,
            _ => 1,
        };
    }

    // The text after the number.
    public static string GetText(CssUnit unit)
    {
        return unit switch
        {
            CssUnit.Unknown or CssUnit.Number or CssUnit.Integer or CssUnit.UserUnit => "",
            CssUnit.Percentage => "%",
            CssUnit.Em or CssUnit.QuirkyEm => "em",
            CssUnit.Ex => "ex",
            CssUnit.Cap => "cap",
            CssUnit.Ch => "ch",
            CssUnit.Ic => "ic",
            CssUnit.Lh => "lh",
            CssUnit.Rem => "rem",
            CssUnit.Rex => "rex",
            CssUnit.Rcap => "rcap",
            CssUnit.Rch => "rch",
            CssUnit.Ric => "ric",
            CssUnit.Rlh => "rlh",
            CssUnit.Pixel => "px",
            CssUnit.Centimeter => "cm",
            CssUnit.Millimeter => "mm",
            CssUnit.QuarterMillimeter => "q",
            CssUnit.Inch => "in",
            CssUnit.Point => "pt",
            CssUnit.Pica => "pc",
            CssUnit.ViewportWidth => "vw",
            CssUnit.ViewportHeight => "vh",
            CssUnit.ViewportInline => "vi",
            CssUnit.ViewportBlock => "vb",
            CssUnit.ViewportMinimum => "vmin",
            CssUnit.ViewportMaximum => "vmax",
            CssUnit.SmallViewportWidth => "svw",
            CssUnit.SmallViewportHeight => "svh",
            CssUnit.SmallViewportInline => "svi",
            CssUnit.SmallViewportBlock => "svb",
            CssUnit.SmallViewportMinimum => "svmin",
            CssUnit.SmallViewportMaximum => "svmax",
            CssUnit.LargeViewportWidth => "lvw",
            CssUnit.LargeViewportHeight => "lvh",
            CssUnit.LargeViewportInline => "lvi",
            CssUnit.LargeViewportBlock => "lvb",
            CssUnit.LargeViewportMinimum => "lvmin",
            CssUnit.LargeViewportMaximum => "lvmax",
            CssUnit.DynamicViewportWidth => "dvw",
            CssUnit.DynamicViewportHeight => "dvh",
            CssUnit.DynamicViewportInline => "dvi",
            CssUnit.DynamicViewportBlock => "dvb",
            CssUnit.DynamicViewportMinimum => "dvmin",
            CssUnit.DynamicViewportMaximum => "dvmax",
            CssUnit.ContainerWidth => "cqw",
            CssUnit.ContainerHeight => "cqh",
            CssUnit.ContainerInline => "cqi",
            CssUnit.ContainerBlock => "cqb",
            CssUnit.ContainerMinimum => "cqmin",
            CssUnit.ContainerMaximum => "cqmax",
            CssUnit.Degree => "deg",
            CssUnit.Radian => "rad",
            CssUnit.Gradian => "grad",
            CssUnit.Turn => "turn",
            CssUnit.Millisecond => "ms",
            CssUnit.Second => "s",
            CssUnit.Hertz => "hz",
            CssUnit.Kilohertz => "khz",
            CssUnit.DotsPerPixel => "dppx",
            CssUnit.PixelRatio => "x",
            CssUnit.DotsPerInch => "dpi",
            CssUnit.DotsPerCentimeter => "dpcm",
            CssUnit.Fraction => "fr",
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "The unit is not defined."),
        };
    }

    // CSS ignores the case of a unit.
    public static CssUnit Find(ReadOnlySpan<char> name)
    {
        if (name.Length > MaximumLength)
        {
            return CssUnit.Unknown;
        }

        Span<char> lowercaseName = stackalloc char[MaximumLength];
        CssCharacters.ToLowercase(name, lowercaseName);
        return lowercaseName[..name.Length] switch
        {
            "em" => CssUnit.Em,
            "ex" => CssUnit.Ex,
            "cap" => CssUnit.Cap,
            "ch" => CssUnit.Ch,
            "ic" => CssUnit.Ic,
            "lh" => CssUnit.Lh,
            "rem" => CssUnit.Rem,
            "rex" => CssUnit.Rex,
            "rcap" => CssUnit.Rcap,
            "rch" => CssUnit.Rch,
            "ric" => CssUnit.Ric,
            "rlh" => CssUnit.Rlh,
            "__qem" => CssUnit.QuirkyEm,
            "px" => CssUnit.Pixel,
            "cm" => CssUnit.Centimeter,
            "mm" => CssUnit.Millimeter,
            "q" => CssUnit.QuarterMillimeter,
            "in" => CssUnit.Inch,
            "pt" => CssUnit.Point,
            "pc" => CssUnit.Pica,
            "vw" => CssUnit.ViewportWidth,
            "vh" => CssUnit.ViewportHeight,
            "vi" => CssUnit.ViewportInline,
            "vb" => CssUnit.ViewportBlock,
            "vmin" => CssUnit.ViewportMinimum,
            "vmax" => CssUnit.ViewportMaximum,
            "svw" => CssUnit.SmallViewportWidth,
            "svh" => CssUnit.SmallViewportHeight,
            "svi" => CssUnit.SmallViewportInline,
            "svb" => CssUnit.SmallViewportBlock,
            "svmin" => CssUnit.SmallViewportMinimum,
            "svmax" => CssUnit.SmallViewportMaximum,
            "lvw" => CssUnit.LargeViewportWidth,
            "lvh" => CssUnit.LargeViewportHeight,
            "lvi" => CssUnit.LargeViewportInline,
            "lvb" => CssUnit.LargeViewportBlock,
            "lvmin" => CssUnit.LargeViewportMinimum,
            "lvmax" => CssUnit.LargeViewportMaximum,
            "dvw" => CssUnit.DynamicViewportWidth,
            "dvh" => CssUnit.DynamicViewportHeight,
            "dvi" => CssUnit.DynamicViewportInline,
            "dvb" => CssUnit.DynamicViewportBlock,
            "dvmin" => CssUnit.DynamicViewportMinimum,
            "dvmax" => CssUnit.DynamicViewportMaximum,
            "cqw" => CssUnit.ContainerWidth,
            "cqh" => CssUnit.ContainerHeight,
            "cqi" => CssUnit.ContainerInline,
            "cqb" => CssUnit.ContainerBlock,
            "cqmin" => CssUnit.ContainerMinimum,
            "cqmax" => CssUnit.ContainerMaximum,
            "deg" => CssUnit.Degree,
            "rad" => CssUnit.Radian,
            "grad" => CssUnit.Gradian,
            "turn" => CssUnit.Turn,
            "ms" => CssUnit.Millisecond,
            "s" => CssUnit.Second,
            "hz" => CssUnit.Hertz,
            "khz" => CssUnit.Kilohertz,
            "dppx" => CssUnit.DotsPerPixel,
            "x" => CssUnit.PixelRatio,
            "dpi" => CssUnit.DotsPerInch,
            "dpcm" => CssUnit.DotsPerCentimeter,
            "fr" => CssUnit.Fraction,
            _ => CssUnit.Unknown,
        };
    }
}
