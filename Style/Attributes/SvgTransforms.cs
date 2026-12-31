using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Dom.Svg;

namespace HyperText.Style.Attributes;

// Turns the attribute "transform" of SVG into a value of the property with the same name. The
// attribute has its own grammar.
internal static class SvgTransforms
{
    // The result is null if the text contains an error.
    public static CssValue? CreateValue(string text)
    {
        if (SvgTransform.ParseList(text) is not { } transforms)
        {
            return null;
        }

        return transforms.IsEmpty
            ? CssKeywordValue.Create(CssValueKeyword.None)
            : new CssListValue(CssListSeparator.Space, ImmutableArray.CreateRange(transforms, CreateFunction));
    }

    private static CssValue CreateFunction(SvgTransform transform)
    {
        var matrix = transform.Matrix;
        switch (transform.Kind)
        {
            case SvgTransformKind.Matrix:
                return new CssFunctionValue(
                    CssValueKeyword.Matrix,
                    [
                        CreateNumber(matrix.M11),
                        CreateNumber(matrix.M12),
                        CreateNumber(matrix.M21),
                        CreateNumber(matrix.M22),
                        CreateNumber(matrix.M41),
                        CreateNumber(matrix.M42),
                    ]);
            case SvgTransformKind.Translation:
                return new CssFunctionValue(CssValueKeyword.Translate, [CreatePixels(matrix.M41), CreatePixels(matrix.M42)]);
            case SvgTransformKind.Scaling:
                return new CssFunctionValue(CssValueKeyword.Scale, [CreateNumber(matrix.M11), CreateNumber(matrix.M22)]);
            case SvgTransformKind.Rotation:
                // Only the attribute can have a center in the function.
                var center = transform.Center;
                return center.X == 0 && center.Y == 0
                    ? new CssFunctionValue(CssValueKeyword.Rotate, [CreateAngle(transform.Angle)])
                    : new CssFunctionValue(CssValueKeyword.Rotate, [CreateAngle(transform.Angle), CreatePixels(center.X), CreatePixels(center.Y)]);
            case SvgTransformKind.HorizontalSkew:
                return new CssFunctionValue(CssValueKeyword.SkewX, [CreateAngle(transform.Angle)]);
            case SvgTransformKind.VerticalSkew:
                return new CssFunctionValue(CssValueKeyword.SkewY, [CreateAngle(transform.Angle)]);
            default:
                throw new InvalidOperationException($"The kind {transform.Kind} is not defined.");
        }
    }

    private static CssNumericValue CreateNumber(double number)
    {
        return CssNumericValue.Create(number, CssUnit.Number);
    }

    private static CssNumericValue CreatePixels(double pixels)
    {
        return CssNumericValue.Create(pixels, CssUnit.Pixel);
    }

    private static CssNumericValue CreateAngle(double degrees)
    {
        return CssNumericValue.Create(degrees, CssUnit.Degree);
    }
}
