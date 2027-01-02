using System;
using System.Drawing;
using HyperText.Layout.Svg;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout;

/// <summary>
/// The font and the other properties of a text, as <see cref="TextMeasurer.FindFont" /> returns
/// them. All sizes are in CSS pixels.
/// </summary>
/// <remarks>Only the thread of the <see cref="TextMeasurer" /> can use an instance.</remarks>
public sealed class MeasuredFont
{
    private readonly FontProvider _provider;
    private readonly ComputedStyle _style;
    private readonly FontMetrics _metrics;

    /// <summary>The distance between the baseline and the upper edge of a line.</summary>
    public double Ascent => _metrics.Ascent.ToDouble();

    /// <summary>The distance between the baseline and the lower edge of a line.</summary>
    public double Descent => _metrics.Descent.ToDouble();

    internal MeasuredFont(FontProvider provider, ComputedStyle style)
    {
        _provider = provider;
        _style = style;
        _metrics = provider.GetMetrics(style);
    }

    /// <summary>Calculates how far a line of the font is above the usual baseline.</summary>
    /// <param name="baseline">The line.</param>
    /// <returns>The distance, which is negative for a line below the usual one.</returns>
    public double FindBaselineDistance(SvgBaseline baseline)
    {
        return (SvgBaselines.GetAscent(_metrics, SvgBaseline.Alphabetic) - SvgBaselines.GetAscent(_metrics, baseline)).ToDouble();
    }

    /// <summary>
    /// Measures a text in a single line. Characters that the font lacks come from another one, as
    /// on a page.
    /// </summary>
    /// <param name="text">The text. All spaces count, also those at the ends.</param>
    /// <param name="isRightToLeft">Whether the text consists of Hebrew or Arabic letters.</param>
    /// <returns>The size.</returns>
    public MeasuredText Measure(string text, bool isRightToLeft = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return default;
        }

        var glyphs = _provider.Shape(text, 0, text.Length, _style, isRightToLeft);
        var shape = LetterSpacing.Create(_style).Apply(glyphs, text, true);
        var ink = _provider.FindInkBounds(shape);
        return new MeasuredText(
            shape.SnappedWidth.ToDouble(),
            ink.IsEmpty
                ? RectangleF.Empty
                : RectangleF.FromLTRB(ink.Left, ink.Top, ink.Right, ink.Bottom));
    }
}
