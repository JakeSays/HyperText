using System;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Math;
using Std.Html.Css.Syntax;
using Std.Html.Css.Values;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Geometry;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Layers;

// Creates the matrix for the properties "transform", "translate", "rotate" and "scale".
internal static class TransformFactory
{
    private const float HalfTurn = 180;

    // The rectangle is that of the box with its border. Percentages relate to its size.
    public static Matrix4x4 Create(ComputedStyle style, PhysicalRect rect)
    {
        var size = new Vector2(rect.Size.Width.ToSingle(), rect.Size.Height.ToSingle());
        return Create(style, PaintRect.FromSize(rect.Left.ToSingle(), rect.Top.ToSingle(), size.X, size.Y));
    }

    public static Matrix4x4 Create(ComputedStyle style, PaintRect rect)
    {
        var size = new Vector2(rect.Width, rect.Height);
        var origin = FindOrigin(style.Effect.TransformOrigin, size) + new Vector3(rect.TopLeft, 0);
        var matrix = CreateFunctions(style.Effect.Transform, size, style.EffectiveZoom)
            * CreateScale(FindItems(style.Effect.Scale))
            * CreateRotation(FindItems(style.Effect.Rotate))
            * CreateTranslation(FindItems(style.Effect.Translate), size);
        return Matrix4x4.CreateTranslation(-origin) * matrix * Matrix4x4.CreateTranslation(origin);
    }

    private static Vector3 FindOrigin(CssValue value, Vector2 size)
    {
        return value switch
        {
            CssPairValue pair => new Vector3(ToPixels(pair.First, size.X), ToPixels(pair.Second, size.Y), 0),
            CssListValue { Values: [var x, var y, .. var rest] } =>
                new Vector3(ToPixels(x, size.X), ToPixels(y, size.Y), rest.Length > 0 ? ToPixels(rest[0], 0) : 0),
            _ => new Vector3(size / 2, 0),
        };
    }

    // The functions are applied from the last to the first one.
    private static Matrix4x4 CreateFunctions(CssValue value, Vector2 size, float zoom)
    {
        var matrix = Matrix4x4.Identity;
        foreach (var item in FindItems(value))
        {
            if (item is CssFunctionValue function)
            {
                matrix = CreateFunction(function.Name, function.Arguments, size, zoom) * matrix;
            }
        }

        return matrix;
    }

    // Lengths already contain the zoom, but the numbers of a matrix do not.
    private static Matrix4x4 CreateFunction(CssValueKeyword name, ImmutableArray<CssValue> arguments, Vector2 size, float zoom)
    {
        switch (name)
        {
            case CssValueKeyword.Translate:
            case CssValueKeyword.Translate3d:
                return CreateTranslation(arguments, size);
            case CssValueKeyword.TranslateX:
                return Matrix4x4.CreateTranslation(ToPixels(arguments[0], size.X), 0, 0);
            case CssValueKeyword.TranslateY:
                return Matrix4x4.CreateTranslation(0, ToPixels(arguments[0], size.Y), 0);
            case CssValueKeyword.TranslateZ:
                return Matrix4x4.CreateTranslation(0, 0, ToPixels(arguments[0], 0));
            case CssValueKeyword.Scale:
            case CssValueKeyword.Scale3d:
                return CreateScale(arguments);
            case CssValueKeyword.ScaleX:
                return Matrix4x4.CreateScale(ToNumber(arguments[0]), 1, 1);
            case CssValueKeyword.ScaleY:
                return Matrix4x4.CreateScale(1, ToNumber(arguments[0]), 1);
            case CssValueKeyword.ScaleZ:
                return Matrix4x4.CreateScale(1, 1, ToNumber(arguments[0]));
            case CssValueKeyword.Rotate when arguments is [var angle, var centerX, var centerY]:
                // Only the attribute of SVG has a center.
                var center = new Vector3(ToPixels(centerX, 0), ToPixels(centerY, 0), 0);
                return Matrix4x4.CreateRotationZ(ToRadians(angle), center);
            case CssValueKeyword.Rotate:
            case CssValueKeyword.RotateZ:
                return Matrix4x4.CreateRotationZ(ToRadians(arguments[0]));
            case CssValueKeyword.RotateX:
                return Matrix4x4.CreateRotationX(ToRadians(arguments[0]));
            case CssValueKeyword.RotateY:
                return Matrix4x4.CreateRotationY(ToRadians(arguments[0]));
            case CssValueKeyword.Rotate3d:
                return CreateRotation(arguments);
            case CssValueKeyword.Skew:
                return CreateSkew(ToRadians(arguments[0]), arguments.Length > 1 ? ToRadians(arguments[1]) : 0);
            case CssValueKeyword.SkewX:
                return CreateSkew(ToRadians(arguments[0]), 0);
            case CssValueKeyword.SkewY:
                return CreateSkew(0, ToRadians(arguments[0]));
            case CssValueKeyword.Matrix:
                return new Matrix4x4(
                    ToNumber(arguments[0]),
                    ToNumber(arguments[1]),
                    0,
                    0,
                    ToNumber(arguments[2]),
                    ToNumber(arguments[3]),
                    0,
                    0,
                    0,
                    0,
                    1,
                    0,
                    ToNumber(arguments[4]) * zoom,
                    ToNumber(arguments[5]) * zoom,
                    0,
                    1);
            case CssValueKeyword.Matrix3d:
                return CreateMatrix(arguments, zoom);
            case CssValueKeyword.Perspective:
                return CreatePerspective(arguments[0]);
            default:
                throw new ArgumentOutOfRangeException(nameof(name), name, "The function is not a transformation.");
        }
    }

    private static Matrix4x4 CreateMatrix(ImmutableArray<CssValue> arguments, float zoom)
    {
        const int SideLength = 4;
        var matrix = default(Matrix4x4);
        for (var i = 0; i < arguments.Length; i++)
        {
            matrix[i / SideLength, i % SideLength] = ToNumber(arguments[i]);
        }

        return Matrix4x4.CreateScale(1 / zoom) * matrix * Matrix4x4.CreateScale(zoom);
    }

    private static Matrix4x4 CreatePerspective(CssValue distance)
    {
        var matrix = Matrix4x4.Identity;
        if (distance is not CssKeywordValue)
        {
            matrix.M34 = -1 / MathF.Max(1, ToPixels(distance, 0));
        }

        return matrix;
    }

    private static Matrix4x4 CreateSkew(float x, float y)
    {
        var matrix = Matrix4x4.Identity;
        matrix.M21 = MathF.Tan(x);
        matrix.M12 = MathF.Tan(y);
        return matrix;
    }

    private static Matrix4x4 CreateTranslation(ImmutableArray<CssValue> values, Vector2 size)
    {
        return Matrix4x4.CreateTranslation(
            values.Length > 0 ? ToPixels(values[0], size.X) : 0,
            values.Length > 1 ? ToPixels(values[1], size.Y) : 0,
            values.Length > 2 ? ToPixels(values[2], 0) : 0);
    }

    // A single number is for both directions.
    private static Matrix4x4 CreateScale(ImmutableArray<CssValue> values)
    {
        if (values.IsEmpty)
        {
            return Matrix4x4.Identity;
        }

        var x = ToNumber(values[0]);
        return Matrix4x4.CreateScale(
            x,
            values.Length > 1 ? ToNumber(values[1]) : x,
            values.Length > 2 ? ToNumber(values[2]) : 1);
    }

    // An angle, or an axis with an angle after it
    private static Matrix4x4 CreateRotation(ImmutableArray<CssValue> values)
    {
        const int CompleteLength = 4;
        if (values.IsEmpty)
        {
            return Matrix4x4.Identity;
        }

        var angle = ToRadians(values[^1]);
        if (values.Length < CompleteLength)
        {
            return values[0] switch
            {
                CssKeywordValue { Keyword: CssValueKeyword.X } => Matrix4x4.CreateRotationX(angle),
                CssKeywordValue { Keyword: CssValueKeyword.Y } => Matrix4x4.CreateRotationY(angle),
                _ => Matrix4x4.CreateRotationZ(angle),
            };
        }

        var axis = new Vector3(ToNumber(values[0]), ToNumber(values[1]), ToNumber(values[2]));
        return axis == Vector3.Zero
            ? Matrix4x4.Identity
            : Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), angle);
    }

    private static ImmutableArray<CssValue> FindItems(CssValue value)
    {
        return value switch
        {
            CssKeywordValue => [],
            CssListValue list => list.Values,
            CssPairValue pair => [pair.First, pair.Second],
            _ => [value],
        };
    }

    private static float ToPixels(CssValue value, float size)
    {
        return StyleLength.Create(value).ToSingle(size);
    }

    private static float ToNumber(CssValue value)
    {
        const float FullPercentage = 100;
        return value switch
        {
            CssNumericValue { IsPercentage: true } percentage => (float)percentage.Number / FullPercentage,
            CssNumericValue number => (float)number.Number,
            CssMathValue { Category: CssMathCategory.Percentage } calculation =>
                (float)(calculation.FindKnownNumber() ?? 0) / FullPercentage,
            CssMathValue calculation => (float)(calculation.FindKnownNumber() ?? 0),
            _ => 0,
        };
    }

    private static float ToRadians(CssValue value)
    {
        var degrees = value switch
        {
            CssNumericValue { Number: 0 } => 0,
            CssNumericValue number => number.Number * CssUnits.GetCanonicalFactor(number.Unit),
            CssMathValue calculation => calculation.FindKnownNumber() ?? 0,
            _ => 0,
        };
        return (float)(degrees * Math.PI / HalfTurn);
    }
}
