using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Text;
using HyperText.Style.Values;

namespace HyperText.Layout.Placements;

// Describes the lines below, above and through a text for an application.
internal sealed class DecorationFactory
{
    private readonly DecorationPlacer _placer;
    private readonly FontProvider _fonts;
    private readonly PlacementUnits _units;

    // The element of an SVG image that defines the colors of the lines, or null for all other texts
    private readonly Element? _paintElement;

    public DecorationFactory(DecorationPlacer placer, FontProvider fonts, PlacementUnits units, Element? paintElement)
    {
        _placer = placer;
        _fonts = fonts;
        _units = units;
        _paintElement = paintElement;
    }

    // Each decoration has the box of the element that it comes from. The letters are null if the
    // lines do not have gaps. They start at the origin on the baseline.
    public ImmutableArray<DecorationPlacement> Create(
        ImmutableArray<TextDecoration> decorations,
        DecoratingBox[] boxes,
        ShapedText? letters,
        Vector2 origin,
        float ascent)
    {
        var result = ImmutableArray.CreateBuilder<DecorationPlacement>();
        foreach (var line in _placer.FindLinesBehindText(decorations, boxes))
        {
            var gaps = letters is null
                ? []
                : _placer.FindGaps(line, letters, origin, ascent, _fonts);
            result.Add(Create(line, gaps));
        }

        foreach (var line in _placer.FindLinesThroughText(decorations, boxes))
        {
            result.Add(Create(line, []));
        }

        return result.DrainToImmutable();
    }

    private static DecorationKind FindKind(StyleTextLines line)
    {
        switch (line)
        {
            case StyleTextLines.Underline:
                return DecorationKind.Underline;
            case StyleTextLines.Overline:
                return DecorationKind.Overline;
            case StyleTextLines.LineThrough:
                return DecorationKind.LineThrough;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(line), line, "The line is not a single one.");
        }
    }

    private static PaintPath CreateWave(PlacedDecoration line)
    {
        var wave = WaveShape.Create(line.Line, line.Rect);
        var path = new PaintPathBuilder();
        path.MoveTo(new Vector2(wave.Start, wave.Middle));
        for (var x = wave.Start; x < wave.Rect.Right + wave.WaveLength; x += wave.WaveLength)
        {
            var center = x + (wave.WaveLength / 2);
            path.CurveTo(
                new Vector2(center, wave.Middle + wave.ControlDistance),
                new Vector2(center, wave.Middle - wave.ControlDistance),
                new Vector2(x + wave.WaveLength, wave.Middle));
        }

        return path.Build();
    }

    private DecorationPlacement Create(PlacedDecoration line, List<PaintRect> gaps)
    {
        var style = line.Line.Style;
        var color = _paintElement is null
            ? line.Decoration.Color.ToString()
            : null;
        var wave = style is CssValueKeyword.Wavy
            ? ShapePath.Create(CreateWave(line), _units)
            : null;
        return new DecorationPlacement(
            FindKind(line.Kind),
            _units.ConvertRect(line.Bounds),
            line.Thickness * _units.Scale,
            CssKeywordValue.Create(style).ToString(),
            color,
            _paintElement,
            FindLines(line),
            wave,
            [.. gaps.ConvertAll(_units.ConvertRect)]);
    }

    private ImmutableArray<RectangleF> FindLines(PlacedDecoration line)
    {
        switch (line.Line.Style)
        {
            case CssValueKeyword.Solid:
                return [Convert(line.Rect)];
            case CssValueKeyword.Double:
                return [Convert(line.Rect), Convert(line.Rect.Move(0, line.Line.DoubleOffset))];
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
                return [_units.ConvertRect(line.Bounds)];
            case CssValueKeyword.Wavy:
                return [];
            default:
                throw new System.ArgumentOutOfRangeException(nameof(line), line.Line.Style, "The style of the line is not defined.");
        }

        // Lines in SVG images do not have to be on whole pixels.
        RectangleF Convert(PaintRect rect)
        {
            var area = _paintElement is null
                ? PlacedDecoration.Snap(rect)
                : rect;
            return _units.ConvertRect(area);
        }
    }
}
