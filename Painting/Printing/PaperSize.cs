using System;
using System.Globalization;

namespace HyperText.Painting.Printing;

/// <summary>
/// The size of a sheet of paper that stands upright. The unit is 1/96 inch, which is a CSS pixel.
/// </summary>
public sealed class PaperSize
{
    private const double UnitsPerInch = 96;
    private const double MillimetersPerInch = 25.4;

    // The regions that use paper from the United States
    private const string LetterRegions = "|US|CA|MX|PR|PH|CL|CO|CR|GT|NI|PA|SV|VE|";

    /// <summary>The size A3, 297 × 420 mm.</summary>
    public static PaperSize A3 { get; } = FromMillimeters(297, 420);

    /// <summary>The size A4, 210 × 297 mm.</summary>
    public static PaperSize A4 { get; } = FromMillimeters(210, 297);

    /// <summary>The size A5, 148 × 210 mm.</summary>
    public static PaperSize A5 { get; } = FromMillimeters(148, 210);

    /// <summary>The size Letter, 8.5 × 11 inches.</summary>
    public static PaperSize Letter { get; } = FromInches(8.5, 11);

    /// <summary>The size Legal, 8.5 × 14 inches.</summary>
    public static PaperSize Legal { get; } = FromInches(8.5, 14);

    /// <summary>The size Tabloid, 11 × 17 inches.</summary>
    public static PaperSize Tabloid { get; } = FromInches(11, 17);

    /// <summary>The usual size in the region of the user: Letter or A4.</summary>
    public static PaperSize Default => LetterRegions.Contains($"|{RegionInfo.CurrentRegion.TwoLetterISORegionName}|", StringComparison.Ordinal)
        ? Letter
        : A4;

    /// <summary>The width in units of 1/96 inch.</summary>
    public double Width { get; }

    /// <summary>The height in units of 1/96 inch.</summary>
    public double Height { get; }

    /// <summary>Creates a size.</summary>
    /// <param name="width">The width in units of 1/96 inch.</param>
    /// <param name="height">The height in units of 1/96 inch.</param>
    public PaperSize(double width, double height)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        Width = width;
        Height = height;
    }

    /// <summary>Creates a size from millimeters.</summary>
    /// <param name="width">The width in millimeters.</param>
    /// <param name="height">The height in millimeters.</param>
    /// <returns>The size.</returns>
    public static PaperSize FromMillimeters(double width, double height)
    {
        return FromInches(width / MillimetersPerInch, height / MillimetersPerInch);
    }

    /// <summary>Creates a size from inches.</summary>
    /// <param name="width">The width in inches.</param>
    /// <param name="height">The height in inches.</param>
    /// <returns>The size.</returns>
    public static PaperSize FromInches(double width, double height)
    {
        return new PaperSize(width * UnitsPerInch, height * UnitsPerInch);
    }
}
