using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>
/// One transformation of a <c>transform</c> attribute, for example <c>rotate(45)</c>. An instance
/// never changes.
/// </summary>
public sealed class SvgTransform
{
    // The numbers in the parentheses.
    private readonly ImmutableArray<double> _arguments;

    /// <summary>What the transformation does.</summary>
    public SvgTransformKind Kind { get; }

    /// <summary>The transformation in the form of a matrix.</summary>
    public DomMatrix Matrix { get; }

    /// <summary>The angle of a rotation or skew in degrees, and 0 for the other kinds.</summary>
    public double Angle { get; }

    /// <summary>The center of a rotation. For the other kinds, this is the origin.</summary>
    public DomPoint Center { get; }

    private SvgTransform(SvgTransformKind kind, DomMatrix matrix, double angle, DomPoint center, ImmutableArray<double> arguments)
    {
        foreach (var argument in arguments)
        {
            if (!double.IsFinite(argument))
            {
                throw new ArgumentOutOfRangeException(nameof(arguments), argument, "The number must be finite.");
            }
        }

        Kind = kind;
        Matrix = matrix;
        Angle = angle;
        Center = center;
        _arguments = arguments;
    }

    /// <summary>Creates any transformation.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>The transformation.</returns>
    /// <exception cref="ArgumentException">The matrix leaves the plane.</exception>
    public static SvgTransform CreateFromMatrix(DomMatrix matrix)
    {
        return matrix.Is2D
            ? new SvgTransform(SvgTransformKind.Matrix, matrix, 0, default, [matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M41, matrix.M42])
            : throw new ArgumentException("SVG only has transformations in the plane.", nameof(matrix));
    }

    /// <summary>Creates a movement.</summary>
    /// <param name="x">The distance to the right.</param>
    /// <param name="y">The distance down.</param>
    /// <returns>The transformation.</returns>
    public static SvgTransform CreateTranslation(double x, double y = 0)
    {
        return new SvgTransform(SvgTransformKind.Translation, DomMatrix.Identity.Translate(x, y), 0, default, [x, y]);
    }

    /// <summary>Creates a change of the size.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor, or null for the horizontal one.</param>
    /// <returns>The transformation.</returns>
    public static SvgTransform CreateScaling(double scaleX, double? scaleY = null)
    {
        return new SvgTransform(SvgTransformKind.Scaling, DomMatrix.Identity.Scale(scaleX, scaleY), 0, default, [scaleX, scaleY ?? scaleX]);
    }

    /// <summary>Creates a rotation.</summary>
    /// <param name="angle">The angle in degrees. A positive one turns clockwise.</param>
    /// <param name="center">The point that stays at its place.</param>
    /// <returns>The transformation.</returns>
    public static SvgTransform CreateRotation(double angle, DomPoint center = default)
    {
        var matrix = DomMatrix.Identity.Translate(center.X, center.Y).Rotate(angle).Translate(-center.X, -center.Y);
        ImmutableArray<double> arguments = center == default
            ? [angle]
            : [angle, center.X, center.Y];
        return new SvgTransform(SvgTransformKind.Rotation, matrix, angle, center, arguments);
    }

    /// <summary>Creates a horizontal skew.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The transformation.</returns>
    public static SvgTransform CreateHorizontalSkew(double angle)
    {
        return new SvgTransform(SvgTransformKind.HorizontalSkew, DomMatrix.Identity.SkewX(angle), angle, default, [angle]);
    }

    /// <summary>Creates a vertical skew.</summary>
    /// <param name="angle">The angle in degrees.</param>
    /// <returns>The transformation.</returns>
    public static SvgTransform CreateVerticalSkew(double angle)
    {
        return new SvgTransform(SvgTransformKind.VerticalSkew, DomMatrix.Identity.SkewY(angle), angle, default, [angle]);
    }

    /// <summary>Reads the value of a <c>transform</c> attribute.</summary>
    /// <param name="text">The text, for example <c>translate(10 20) rotate(45)</c>.</param>
    /// <returns>The transformations, or null if the text is not valid.</returns>
    public static ImmutableArray<SvgTransform>? ParseList(string text)
    {
        var transforms = ImmutableArray.CreateBuilder<SvgTransform>();
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        while (!reader.IsAtEnd)
        {
            if (Read(ref reader) is not { } transform)
            {
                return null;
            }

            transforms.Add(transform);
            if (reader.SkipSeparator() && reader.IsAtEnd)
            {
                return null;
            }
        }

        return transforms.DrainToImmutable();
    }

    /// <summary>Combines several transformations.</summary>
    /// <param name="transforms">The transformations in the order of the attribute.</param>
    /// <returns>A single transformation, or null for an empty list.</returns>
    public static SvgTransform? Combine(ImmutableArray<SvgTransform> transforms)
    {
        return transforms.IsEmpty
            ? null
            : CreateFromMatrix(transforms.Aggregate(DomMatrix.Identity, (matrix, transform) => matrix.Multiply(transform.Matrix)));
    }

    /// <summary>Returns the form of the transformation in markup.</summary>
    /// <returns>The text, for example <c>rotate(45)</c>.</returns>
    public override string ToString()
    {
        return $"{GetFunctionName(Kind)}({string.Join(' ', _arguments.Select(NumberRules.Format))})";
    }

    private static string GetFunctionName(SvgTransformKind kind)
    {
        return kind switch
        {
            SvgTransformKind.Matrix => "matrix",
            SvgTransformKind.Translation => "translate",
            SvgTransformKind.Scaling => "scale",
            SvgTransformKind.Rotation => "rotate",
            SvgTransformKind.HorizontalSkew => "skewX",
            SvgTransformKind.VerticalSkew => "skewY",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is not defined."),
        };
    }

    private static SvgTransform? Read(ref SvgReader reader)
    {
        var name = reader.ReadLetters().ToString();
        reader.SkipSpaces();
        if (!reader.SkipCharacter('(') || ReadArguments(ref reader) is not { } arguments)
        {
            return null;
        }

        return (name, arguments) switch
        {
            ("matrix", [_, _, _, _, _, _]) => CreateFromMatrix(new(arguments.AsSpan())),
            ("translate", [var x]) => CreateTranslation(x),
            ("translate", [var x, var y]) => CreateTranslation(x, y),
            ("scale", [var scale]) => CreateScaling(scale),
            ("scale", [var scaleX, var scaleY]) => CreateScaling(scaleX, scaleY),
            ("rotate", [var angle]) => CreateRotation(angle),
            ("rotate", [var angle, var centerX, var centerY]) => CreateRotation(angle, new(centerX, centerY)),
            ("skewX", [var angle]) => CreateHorizontalSkew(angle),
            ("skewY", [var angle]) => CreateVerticalSkew(angle),
            _ => null,
        };
    }

    // The result is null if the closing parenthesis is missing, or if there is something else than
    // numbers.
    private static ImmutableArray<double>? ReadArguments(ref SvgReader reader)
    {
        var arguments = ImmutableArray.CreateBuilder<double>();
        reader.SkipSpaces();
        while (reader.ReadNumber(out var argument))
        {
            arguments.Add(argument);
            if (!reader.SkipSeparator() && reader.SkipCharacter(')'))
            {
                return arguments.DrainToImmutable();
            }
        }

        return null;
    }
}
