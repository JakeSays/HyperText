using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;
using TextNode = HyperText.Dom.Text;

namespace HyperText.Layout.Placements;

/// <summary>
/// The part of a text in one line, or a text of an SVG image. The style is that of
/// <see cref="Placement.Element" />, for example its color.
/// </summary>
/// <remarks>
/// The places of the glyphs, of the baseline and of the decorations are always those of a
/// horizontal line. <see cref="LineTransform" /> turns or moves them for vertical text and in SVG
/// images.
/// </remarks>
public sealed class TextPlacement : Placement
{
    private readonly ShapedText? _shape;

    // The start of the glyphs on the baseline, in the units of the layout
    private readonly Vector2 _origin;
    private readonly PlacementUnits _lineUnits;

    // The characters of the whole block. A text only exists as an object of its own after somebody
    // reads it.
    private readonly string _blockText;
    private readonly TextRange _characters;
    private string? _text;
    private GlyphList? _glyphs;

    /// <summary>
    /// The visible characters, after <c>text-transform</c> and after the removal of superfluous
    /// spaces. The text is empty for the large symbols of formulas, and for the lines beside
    /// several digits that share the place of one character.
    /// </summary>
    public string Text => _text ??= _blockText[_characters.Start.._characters.End];

    /// <summary>
    /// The text of the document that the characters come from, or null for other text such as a
    /// list number, a hyphen or an ellipsis.
    /// </summary>
    public TextNode? Node { get; }

    /// <summary>The place of the first character in <see cref="Node" />.</summary>
    public int Start { get; }

    /// <summary>The place after the last character in <see cref="Node" />.</summary>
    public int End { get; }

    /// <summary>
    /// Whether the direction of the text is from right to left. The glyphs are always in the order
    /// from left to right.
    /// </summary>
    public bool IsRightToLeft { get; }

    /// <summary>
    /// The vertical place of the baseline, in the coordinates of a horizontal line.
    /// </summary>
    public float Baseline { get; }

    /// <summary>
    /// The matrix from the coordinates of a horizontal line, which all places in this object have,
    /// to those of <see cref="Placement.Bounds" />. It is null if both are the same, which is the
    /// case for nearly all texts outside SVG images.
    /// </summary>
    public Matrix3x2? LineTransform { get; }

    /// <summary>
    /// Whether this is a text of an SVG image. The properties <c>fill</c> and <c>stroke</c> then
    /// define its look, and for all other texts, <c>-webkit-text-fill-color</c> and
    /// <c>-webkit-text-stroke</c> do. The value is false for the text in a <c>foreignObject</c>
    /// element.
    /// </summary>
    public bool IsSvgText { get; internal set; }

    /// <summary>
    /// Whether the text is visible. This is false with <c>visibility: hidden</c>, and if an
    /// ellipsis replaces the text.
    /// </summary>
    public bool IsVisible { get; internal set; } = true;

    /// <summary>The glyphs, in groups with the same font.</summary>
    public ImmutableArray<GlyphGroup> Glyphs => (_glyphs ??= CreateGlyphs()).Groups;

    /// <summary>
    /// The lines below, above and through the text, from the lowest to the highest.
    /// </summary>
    public ImmutableArray<DecorationPlacement> Decorations { get; internal set; } = [];

    /// <summary>
    /// The marks beside the characters from the property <c>text-emphasis</c>. Their color is the
    /// value of <c>text-emphasis-color</c>.
    /// </summary>
    public ImmutableArray<GlyphGroup> EmphasisMarks { get; internal set; } = [];

    internal TextPlacement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform, TextSource source)
        : base(owner, bounds, transform)
    {
        _shape = source.Shape;
        _origin = source.Origin;
        _lineUnits = source.LineUnits;
        _blockText = source.BlockText;
        _characters = source.Characters;
        Node = source.Node;
        Start = source.NodeStart;
        End = source.NodeEnd;
        IsRightToLeft = source.Shape?.IsRightToLeft is true;
        Baseline = source.LineUnits.ConvertPoint(source.Origin).Y;
        LineTransform = source.LineTransform;
    }

    private GlyphList CreateGlyphs()
    {
        var glyphs = _shape is null
            ? []
            : GlyphList.Create(_shape, _origin, _characters.Start, _lineUnits);
        return new GlyphList(glyphs);
    }
}
