using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Math;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Style.Values;

// Creates matrices from the computed values of "transform" and similar properties. Percentages
// relate to a size, which is that of the box.
internal static class TransformFunctions
{
    private const float FullPercentage = 100;
    private const float HalfTurn = 180;

    // The functions are applied from the last to the first one.
    public static Matrix4x4 Create(CssValue value, Vector2 size, float zoom)
    {
        return Create(FindItems(value).AsSpan(), size, zoom);
    }

    public static Matrix4x4 Create(ReadOnlySpan<CssValue> functions, Vector2 size, float zoom)
    {
        var matrix = Matrix4x4.Identity;
        foreach (var item in functions)
        {
            var next = item switch
            {
                CssFunctionValue function => CreateFunction(function.Name, function.Arguments, size, zoom),
                TransformMixValue mixture => mixture.CreateMatrix(size, zoom),
                _ => Matrix4x4.Identity,
            };
            matrix = next * matrix;
        }

        return matrix;
    }

    public static Matrix4x4 CreatePerspective(CssValue distance)
    {
        var matrix = Matrix4x4.Identity;
        if (distance is not CssKeywordValue)
        {
            matrix.M34 = -1 / MathF.Max(1, ToPixels(distance, 0));
        }

        return matrix;
    }

    // The value is that of the property "translate".
    public static Matrix4x4 CreateTranslation(CssValue value, Vector2 size)
    {
        return CreateTranslation(FindItems(value), size);
    }

    // The value is that of the property "scale".
    public static Matrix4x4 CreateScale(CssValue value)
    {
        return CreateScale(FindItems(value));
    }

    // The value is that of the property "rotate".
    public static Matrix4x4 CreateRotation(CssValue value)
    {
        return CreateRotation(FindItems(value));
    }

    public static ImmutableArray<CssValue> FindItems(CssValue value)
    {
        return value switch
        {
            CssKeywordValue => [],
            CssListValue list => list.Values,
            CssPairValue pair => [pair.First, pair.Second],
            _ => [value],
        };
    }

    // The order of the operations is that of Chromium, because it changes the last digit.
    public static float ToPixels(CssValue value, float size)
    {
        var length = StyleLength.Create(value);
        return length.Kind is StyleLengthKind.Percentage
            ? size * length.Percentage / FullPercentage
            : length.Resolve(size);
    }

    public static float ToNumber(CssValue value)
    {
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

    public static double ToDegrees(CssValue value)
    {
        return value switch
        {
            CssNumericValue { Number: 0 } => 0,
            CssNumericValue number => number.Number * CssUnits.GetCanonicalFactor(number.Unit),
            CssMathValue calculation => calculation.FindKnownNumber() ?? 0,
            _ => 0,
        };
    }

    // The axis of the functions and of the property "rotate". It is that of the depth if the value
    // does not contain one.
    public static Vector3 FindAxis(CssValueKeyword? name, ImmutableArray<CssValue> arguments)
    {
        const int CompleteLength = 4;
        if (arguments.Length >= CompleteLength)
        {
            return new Vector3(ToNumber(arguments[0]), ToNumber(arguments[1]), ToNumber(arguments[2]));
        }

        return name switch
        {
            CssValueKeyword.RotateX => Vector3.UnitX,
            CssValueKeyword.RotateY => Vector3.UnitY,
            _ => arguments[0] switch
            {
                CssKeywordValue { Keyword: CssValueKeyword.X } => Vector3.UnitX,
                CssKeywordValue { Keyword: CssValueKeyword.Y } => Vector3.UnitY,
                _ => Vector3.UnitZ,
            },
        };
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
                return Matrix4x4.CreateTranslation(-center) * CreateRotation(Vector3.UnitZ, angle) * Matrix4x4.CreateTranslation(center);
            case CssValueKeyword.Rotate:
            case CssValueKeyword.RotateZ:
                return CreateRotation(Vector3.UnitZ, arguments[0]);
            case CssValueKeyword.RotateX:
                return CreateRotation(Vector3.UnitX, arguments[0]);
            case CssValueKeyword.RotateY:
                return CreateRotation(Vector3.UnitY, arguments[0]);
            case CssValueKeyword.Rotate3d:
                return CreateRotation(arguments);
            case CssValueKeyword.Skew:
                var verticalAngle = arguments.Length > 1
                    ? ToRadians(arguments[1])
                    : 0;
                return CreateSkew(ToRadians(arguments[0]), verticalAngle);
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

    private static Matrix4x4 CreateSkew(float x, float y)
    {
        var matrix = Matrix4x4.Identity;
        matrix.M21 = MathF.Tan(x);
        matrix.M12 = MathF.Tan(y);
        return matrix;
    }

    private static Matrix4x4 CreateTranslation(ImmutableArray<CssValue> values, Vector2 size)
    {
        return Matrix4x4.CreateTranslation(FindDistance(0, size.X), FindDistance(1, size.Y), FindDistance(2, 0));

        float FindDistance(int index, float length)
        {
            return index < values.Length
                ? ToPixels(values[index], length)
                : 0;
        }
    }

    // A single number is for both directions.
    private static Matrix4x4 CreateScale(ImmutableArray<CssValue> values)
    {
        if (values.IsEmpty)
        {
            return Matrix4x4.Identity;
        }

        var x = ToNumber(values[0]);
        var y = values.Length > 1
            ? ToNumber(values[1])
            : x;
        var z = values.Length > 2
            ? ToNumber(values[2])
            : 1;
        return Matrix4x4.CreateScale(x, y, z);
    }

    // An angle, or an axis with an angle after it
    private static Matrix4x4 CreateRotation(ImmutableArray<CssValue> values)
    {
        if (values.IsEmpty)
        {
            return Matrix4x4.Identity;
        }

        var axis = FindAxis(null, values);
        return axis == Vector3.Zero
            ? Matrix4x4.Identity
            : CreateRotation(Vector3.Normalize(axis), values[^1]);
    }

    // The axis has the length 1.
    private static Matrix4x4 CreateRotation(Vector3 axis, CssValue angle)
    {
        // The functions for four dimensions do not have exact results for a quarter or half of a
        // turn, and a printed page would then be a little wider than the paper.
        var turn = Matrix3x2.CreateRotation(ToRadians(angle));
        var cosine = turn.M11;
        var first = axis * axis.X * (1 - cosine);
        var second = axis * axis.Y * (1 - cosine);
        var third = axis * axis.Z * (1 - cosine);
        var sines = axis * turn.M12;
        return new Matrix4x4(
            first.X + cosine,
            first.Y + sines.Z,
            first.Z - sines.Y,
            0,
            second.X - sines.Z,
            second.Y + cosine,
            second.Z + sines.X,
            0,
            third.X + sines.Y,
            third.Y - sines.X,
            third.Z + cosine,
            0,
            0,
            0,
            0,
            1);
    }

    private static float ToRadians(CssValue value)
    {
        return (float)(ToDegrees(value) * Math.PI / HalfTurn);
    }
}
