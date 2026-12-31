using System;
using HyperText.Css;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Decorations;

// How a line at a text looks, apart from its place and its color.
internal readonly struct DecorationLine
{
    // Whether the line is solid, double, dotted, dashed or wavy.
    public CssValueKeyword Style { get; }

    // The distance of the second line of a double one
    public float DoubleOffset { get; }

    public float WaveOffset { get; }

    // The part of the wave that is before this text, because the line starts at an earlier one
    public float WaveShift { get; }

    public DecorationLine(CssValueKeyword style, float doubleOffset, float waveOffset, float waveShift)
    {
        Style = style;
        DoubleOffset = doubleOffset;
        WaveOffset = waveOffset;
        WaveShift = waveShift;
    }

    // The area of the whole line. The rectangle is that of a straight line at the same place.
    public PaintRect FindBounds(PaintRect rect)
    {
        switch (Style)
        {
            case CssValueKeyword.Double:
                return rect.Unite(rect.Move(0, DoubleOffset));
            case CssValueKeyword.Wavy:
                return WaveShape.Create(this, rect).Rect;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
                var thickness = MathF.Round(rect.Height, MidpointRounding.AwayFromZero);
                var middle = MathF.Floor(rect.Top + MathF.Max(rect.Height / 2, 0.5f));
                return new PaintRect(rect.Left, middle - (thickness / 2), rect.Right, middle + (thickness / 2));
            case CssValueKeyword.Solid:
                return rect;
            default:
                throw new InvalidOperationException($"The style {Style} of the line is not defined.");
        }
    }
}
