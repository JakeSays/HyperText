using System;
using HyperText.Layout.Geometry;
using HyperText.Style.Values;

namespace HyperText.Layout.Decorations;

// A line below, above or through a text, with its place
internal sealed class PlacedDecoration
{
    // The properties of the element that the line comes from, such as its color
    public TextDecoration Decoration { get; }

    // Which one of the lines of the property "text-decoration-line" this is.
    public StyleTextLines Kind { get; }

    public DecorationLine Line { get; }

    // The area of a straight line. A double line has a second one, and a wavy line goes beyond it.
    public PaintRect Rect { get; }

    public float Thickness { get; }

    // The area of the whole line
    public PaintRect Bounds => Line.FindBounds(Rect);

    public PlacedDecoration(TextDecoration decoration, StyleTextLines kind, DecorationLine line, PaintRect rect, float thickness)
    {
        Decoration = decoration;
        Kind = kind;
        Line = line;
        Rect = rect;
        Thickness = thickness;
    }

    // Moves a straight line to whole pixels, so that it looks sharp.
    public static PaintRect Snap(PaintRect line)
    {
        const float Half = 0.5f;
        var top = MathF.Floor(line.Top + Half);
        return new PaintRect(line.Left, top, line.Right, top + MathF.Max(1, MathF.Floor(line.Height)));
    }
}
