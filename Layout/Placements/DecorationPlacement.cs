using System.Collections.Immutable;
using System.Drawing;
using HyperText.Dom;

namespace HyperText.Layout.Placements;

/// <summary>
/// A line below, above or through a text, with the coordinates of
/// <see cref="TextPlacement.LineTransform" />. It can come from an element around the text.
/// </summary>
public sealed class DecorationPlacement
{
    /// <summary>The kind of the line.</summary>
    public DecorationKind Kind { get; }

    /// <summary>
    /// The area of the whole line. A double line has both lines in it, and a wavy one has all of
    /// its waves in it.
    /// </summary>
    public RectangleF Bounds { get; }

    /// <summary>The thickness of a single line.</summary>
    public float Thickness { get; }

    /// <summary>
    /// The value of <c>text-decoration-style</c>: <c>solid</c>, <c>double</c>, <c>dotted</c>,
    /// <c>dashed</c> or <c>wavy</c>.
    /// </summary>
    public string Style { get; }

    /// <summary>
    /// The color as a text of CSS, for example <c>rgb(255, 0, 0)</c>. It is null for a text in an
    /// SVG image, where the properties <c>fill</c> and <c>stroke</c> of <see cref="PaintElement" />
    /// define the look of the line.
    /// </summary>
    public string? Color { get; }

    /// <summary>
    /// The element of an SVG image that defines the look of the line, or null for all other texts.
    /// </summary>
    public Element? PaintElement { get; }

    /// <summary>
    /// The rectangles of the line: two for a double line, one for the styles <c>solid</c>,
    /// <c>dotted</c> and <c>dashed</c>, and none for <c>wavy</c>. Outside of SVG images, solid
    /// lines are on whole pixels of the screen.
    /// </summary>
    public ImmutableArray<RectangleF> Lines { get; }

    /// <summary>
    /// The curve in the middle of a wavy line, or null for all other styles. It is longer than the
    /// line, so <see cref="Bounds" /> limits it.
    /// </summary>
    public ShapePath? Wave { get; }

    /// <summary>
    /// The areas around letters such as "g" where the line is not visible, because of
    /// <c>text-decoration-skip-ink</c>. They are not on whole pixels, but browsers do not draw soft
    /// edges there: a pixel belongs to the gap if its middle does.
    /// </summary>
    public ImmutableArray<RectangleF> Gaps { get; }

    /// <summary>Whether the line is above the glyphs. All other lines are below them.</summary>
    public bool IsAboveText => Kind is DecorationKind.LineThrough;

    internal DecorationPlacement(
        DecorationKind kind,
        RectangleF bounds,
        float thickness,
        string style,
        string? color,
        Element? paintElement,
        ImmutableArray<RectangleF> lines,
        ShapePath? wave,
        ImmutableArray<RectangleF> gaps)
    {
        Kind = kind;
        Bounds = bounds;
        Thickness = thickness;
        Style = style;
        Color = color;
        PaintElement = paintElement;
        Lines = lines;
        Wave = wave;
        Gaps = gaps;
    }
}
