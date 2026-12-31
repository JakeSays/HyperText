using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Decorations;

// The curve of a wavy line. The highest and the lowest points of the wave are in the middle of a
// pixel, where they look best.
internal readonly struct WaveShape
{
    // The visible area. The wave itself is longer, so that both ends look the same.
    public PaintRect Rect { get; }

    // The start of the first wave, which is usually before the area.
    public float Start { get; }

    // The middle between the highest and the lowest points
    public float Middle { get; }

    public float WaveLength { get; }

    // The distance of the control points of the curve from the middle
    public float ControlDistance { get; }

    private WaveShape(PaintRect rect, float start, float middle, float waveLength, float controlDistance)
    {
        Rect = rect;
        Start = start;
        Middle = middle;
        WaveLength = waveLength;
        ControlDistance = controlDistance;
    }

    // The rectangle is that of a straight line with the same thickness.
    public static WaveShape Create(DecorationLine line, PaintRect lineRect)
    {
        var thickness = MathF.Max(1, lineRect.Height);
        var waveLength = 1 + (2 * MathF.Round((2 * thickness) + 0.5f, MidpointRounding.AwayFromZero));
        var controlDistance = 0.5f + MathF.Round((3 * thickness) + 0.5f, MidpointRounding.AwayFromZero);

        // The curve only covers a part of the distance to its control points. The area around it
        // has a whole number of pixels.
        const float CurvePart = 0.288675f;
        const float HalfPixel = 0.5f;
        var extent = (controlDistance * CurvePart) + (lineRect.Height / 2);
        var baseline = lineRect.Top + line.WaveOffset;
        var middle = baseline + HalfPixel;
        var top = baseline + MathF.Floor(HalfPixel - extent);
        var bottom = baseline + MathF.Ceiling(HalfPixel + extent);
        var rect = new PaintRect(lineRect.Left, top, lineRect.Right, bottom);

        // At least one wave is before the visible part.
        var shift = line.WaveShift % waveLength;
        var start = shift < 0
            ? lineRect.Left - shift - (2 * waveLength)
            : lineRect.Left - shift - waveLength;
        return new WaveShape(rect, start, middle, waveLength, controlDistance);
    }
}
