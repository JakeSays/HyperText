using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Style.Values;

namespace HyperText.Painting.Svg;

// Finds the line along a shape or around letters, in CSS pixels.
internal static class SvgStrokes
{
    private const string PathLengthAttribute = "pathLength";

    // The scale is for text, whose coordinates can be different.
    public static StrokeStyle Create(SvgNode node, float scale = 1)
    {
        var shape = node.Style.Shape;
        var width = node.Resolve(shape.StrokeWidth, SvgAxis.Diagonal) * scale;
        var factor = FindDashFactor(node) * scale;
        var offset = node.Resolve(shape.StrokeDashoffset, SvgAxis.Diagonal) * factor;
        return new StrokeStyle(width, GetCap(shape.StrokeLinecap), GetJoin(shape.StrokeLinejoin), shape.StrokeMiterlimit, FindDashes(node, factor), offset);
    }

    // The number of dashes and gaps has to be even, so an odd list is used twice.
    private static ImmutableArray<float> FindDashes(SvgNode node, float factor)
    {
        if (node.Style.Shape.StrokeDasharray is not CssListValue list)
        {
            return [];
        }

        var dashes = ImmutableArray.CreateBuilder<float>(list.Values.Length * 2);
        var sum = 0f;
        foreach (var value in list.Values)
        {
            var dash = node.Resolve(StyleLength.Create(value), SvgAxis.Diagonal) * factor;
            dashes.Add(dash);
            sum += dash;
        }

        if (sum <= 0 || !float.IsFinite(sum))
        {
            return [];
        }

        if (dashes.Count % 2 == 1)
        {
            dashes.AddRange(dashes.ToImmutable());
        }

        return dashes.DrainToImmutable();
    }

    // With the attribute "pathLength", the whole path has another length, and the dashes relate to that.
    private static float FindDashFactor(SvgNode node)
    {
        if (node is not SvgShape { Path: { } path } || node.Element.GetAttributeWithNamespace(null, PathLengthAttribute) is not { } text)
        {
            return 1;
        }

        if (SvgValues.ParseNumber(text) is not ({ } length and >= 0))
        {
            return 1;
        }

        var usedLength = SkiaPaths.GetLength(path);
        return usedLength == 0
            ? 0
            : (float)Math.Min(usedLength / length, float.MaxValue);
    }

    private static LineCap GetCap(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Butt => LineCap.Butt,
            CssValueKeyword.Round => LineCap.Round,
            CssValueKeyword.Square => LineCap.Square,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The shape is not defined."),
        };
    }

    private static LineJoin GetJoin(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.Miter => LineJoin.Miter,
            CssValueKeyword.Round => LineJoin.Round,
            CssValueKeyword.Bevel => LineJoin.Bevel,
            _ => throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The shape is not defined."),
        };
    }
}
