using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style.Values;

namespace HyperText.Layout.Svg;

// The lines below, above and through the letters of an SVG text, in the coordinates of a horizontal
// line
internal sealed class SvgTextDecorations
{
    public ImmutableArray<TextDecoration> Decorations { get; }

    public DecoratingBox[] Boxes { get; }

    public DecorationPlacer Placer { get; }

    // The height of the letters above their baseline
    public float Ascent => Boxes[0].Font.Ascent;

    // The fragment has at least one decoration. The origin is the upper left corner of the text.
    // The series is null if it does not have an effect.
    public SvgTextDecorations(SvgTextFragment fragment, Vector2 origin, DecorationSeries? series, FontProvider fonts)
    {
        var style = fragment.Span.ScaledStyle;
        Decorations = style.Text.Decorations;
        var offset = new PhysicalOffset(LayoutUnit.FromPixels(origin.X), LayoutUnit.FromPixels(origin.Y));
        Boxes = new DecoratingBox[Decorations.Length];
        Array.Fill(Boxes, new DecoratingBox(offset, style, fonts));
        for (var i = 0; series is not null && i < Boxes.Length; i++)
        {
            Boxes[i] = new DecoratingBox(Boxes[i], series.FindPart(fragment.VisualIndex, i));
        }

        Placer = new DecorationPlacer(style, offset, fragment.DrawnLength, default, true);
    }
}
