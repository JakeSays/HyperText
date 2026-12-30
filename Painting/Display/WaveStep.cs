using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Draws a wavy line.
internal sealed class WaveStep : DrawingStep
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

    public float Thickness { get; }

    public PaintColor Color { get; }

    public WaveStep(PaintRect rect, float start, float middle, float waveLength, float controlDistance, float thickness, PaintColor color)
        : base(rect)
    {
        Rect = rect;
        Start = start;
        Middle = middle;
        WaveLength = waveLength;
        ControlDistance = controlDistance;
        Thickness = thickness;
        Color = color;
    }
}
