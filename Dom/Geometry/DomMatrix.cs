using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace HyperText.Dom.Geometry;

/// <summary>
/// A transformation in a plane or in space, as a matrix with four rows and columns.
/// </summary>
/// <remarks>
/// An instance never changes. Every method returns a new matrix that first does the additional
/// transformation, and then the one of the original matrix. All angles are in degrees.
/// </remarks>
public sealed class DomMatrix : IEquatable<DomMatrix>
{
    private const int Size = 4;
    private const int ValueCount = Size * Size;
    private const int PlaneValueCount = 6;

    // The values M11, M12, M13, M14, M21 and so on.
    private readonly ImmutableArray<double> _values;

    /// <summary>The matrix that does not change anything.</summary>
    public static DomMatrix Identity { get; } = new(1, 0, 0, 1, 0, 0);

    /// <summary>
    /// The first value of the first column. In a plane, this is the horizontal size.
    /// </summary>
    public double M11 => _values[0];

    /// <summary>
    /// The second value of the first column. In a plane, this is the vertical skew.
    /// </summary>
    public double M12 => _values[1];

    /// <summary>The third value of the first column.</summary>
    public double M13 => _values[2];

    /// <summary>The fourth value of the first column.</summary>
    public double M14 => _values[3];

    /// <summary>
    /// The first value of the second column. In a plane, this is the horizontal skew.
    /// </summary>
    public double M21 => _values[4];

    /// <summary>
    /// The second value of the second column. In a plane, this is the vertical size.
    /// </summary>
    public double M22 => _values[5];

    /// <summary>The third value of the second column.</summary>
    public double M23 => _values[6];

    /// <summary>The fourth value of the second column.</summary>
    public double M24 => _values[7];

    /// <summary>The first value of the third column.</summary>
    public double M31 => _values[8];

    /// <summary>The second value of the third column.</summary>
    public double M32 => _values[9];

    /// <summary>The third value of the third column.</summary>
    public double M33 => _values[10];

    /// <summary>The fourth value of the third column.</summary>
    public double M34 => _values[11];

    /// <summary>
    /// The first value of the fourth column. In a plane, this is the horizontal movement.
    /// </summary>
    public double M41 => _values[12];

    /// <summary>
    /// The second value of the fourth column. In a plane, this is the vertical movement.
    /// </summary>
    public double M42 => _values[13];

    /// <summary>The third value of the fourth column.</summary>
    public double M43 => _values[14];

    /// <summary>The fourth value of the fourth column.</summary>
    public double M44 => _values[15];

    /// <summary>
    /// Whether the transformation stays in the plane. A matrix from 16 values always counts as one
    /// in space.
    /// </summary>
    public bool Is2D { get; }

    /// <summary>Whether the matrix does not change anything.</summary>
    public bool IsIdentity => HasSameValues(Identity);

    /// <summary>
    /// Creates a transformation in the plane from the values of <c>matrix()</c> in style sheets and
    /// in SVG.
    /// </summary>
    /// <param name="m11">The horizontal size.</param>
    /// <param name="m12">The vertical skew.</param>
    /// <param name="m21">The horizontal skew.</param>
    /// <param name="m22">The vertical size.</param>
    /// <param name="m41">The horizontal movement.</param>
    /// <param name="m42">The vertical movement.</param>
    public DomMatrix(double m11, double m12, double m21, double m22, double m41, double m42)
    {
        _values = [m11, m12, 0, 0, m21, m22, 0, 0, 0, 0, 1, 0, m41, m42, 0, 1];
        Is2D = true;
    }

    /// <summary>Creates a matrix from a list of values.</summary>
    /// <param name="values">
    /// The 6 values of a transformation in the plane, or all 16 values with the first column at the
    /// start.
    /// </param>
    /// <exception cref="ArgumentException">The list has another length.</exception>
    public DomMatrix(ReadOnlySpan<double> values)
    {
        switch (values.Length)
        {
            case PlaneValueCount:
                _values = [values[0], values[1], 0, 0, values[2], values[3], 0, 0, 0, 0, 1, 0, values[4], values[5], 0, 1];
                Is2D = true;
                break;
            case ValueCount:
                _values = [.. values];
                break;
            default:
                throw new ArgumentException("A matrix has 6 or 16 values.", nameof(values));
        }
    }

    private DomMatrix(ImmutableArray<double> values, bool is2D)
    {
        _values = values;
        Is2D = is2D;
    }

    /// <summary>Checks whether two matrices are equal.</summary>
    /// <param name="left">The first matrix, or null.</param>
    /// <param name="right">The second matrix, or null.</param>
    /// <returns>True if all values are equal, or if both are null.</returns>
    public static bool operator ==(DomMatrix? left, DomMatrix? right)
    {
        return left is null
            ? right is null
            : left.Equals(right);
    }

    /// <summary>Checks whether two matrices are different.</summary>
    /// <param name="left">The first matrix, or null.</param>
    /// <param name="right">The second matrix, or null.</param>
    /// <returns>True if any value is different, or if only one of them is null.</returns>
    public static bool operator !=(DomMatrix? left, DomMatrix? right)
    {
        return !(left == right);
    }

    /// <summary>Combines two transformations.</summary>
    /// <param name="other">The transformation that happens first.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix Multiply(DomMatrix other)
    {
        if (Is2D && other.Is2D)
        {
            return new DomMatrix(
                (M11 * other.M11) + (M21 * other.M12),
                (M12 * other.M11) + (M22 * other.M12),
                (M11 * other.M21) + (M21 * other.M22),
                (M12 * other.M21) + (M22 * other.M22),
                (M11 * other.M41) + (M21 * other.M42) + M41,
                (M12 * other.M41) + (M22 * other.M42) + M42);
        }

        var values = ImmutableArray.CreateBuilder<double>(ValueCount);
        for (var column = 0; column < Size; column++)
        {
            for (var row = 0; row < Size; row++)
            {
                var sum = 0.0;
                for (var i = 0; i < Size; i++)
                {
                    sum += _values[(i * Size) + row] * other._values[(column * Size) + i];
                }

                values.Add(sum);
            }
        }

        return new DomMatrix(values.MoveToImmutable(), false);
    }

    /// <summary>Adds a movement.</summary>
    /// <param name="x">The distance to the right.</param>
    /// <param name="y">The distance down.</param>
    /// <param name="z">The distance to the front.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix Translate(double x, double y = 0, double z = 0)
    {
        return Multiply(new([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1], z == 0));
    }

    /// <summary>Adds a change of the size.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor, or null for the horizontal one.</param>
    /// <param name="scaleZ">The factor from back to front.</param>
    /// <param name="origin">The point that stays at its place.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix Scale(double scaleX, double? scaleY = null, double scaleZ = 1, DomPoint origin = default)
    {
        var scaling = new DomMatrix([scaleX, 0, 0, 0, 0, scaleY ?? scaleX, 0, 0, 0, 0, scaleZ, 0, 0, 0, 0, 1], scaleZ == 1);
        return Translate(origin.X, origin.Y, origin.Z)
            .Multiply(scaling)
            .Translate(-origin.X, -origin.Y, -origin.Z);
    }

    /// <summary>Adds a change of the size by the same factor in all directions.</summary>
    /// <param name="scale">The factor.</param>
    /// <param name="origin">The point that stays at its place.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix ScaleUniformly(double scale, DomPoint origin = default)
    {
        return Scale(scale, scale, scale, origin);
    }

    /// <summary>Adds a rotation in the plane.</summary>
    /// <param name="angle">The angle. A positive one turns clockwise.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix Rotate(double angle)
    {
        var sine = Angles.GetSine(angle);
        var cosine = Angles.GetCosine(angle);
        return Multiply(new(cosine, sine, -sine, cosine, 0, 0));
    }

    /// <summary>
    /// Adds rotations around all axes. The one around the horizontal axis happens first.
    /// </summary>
    /// <param name="angleX">The angle around the horizontal axis.</param>
    /// <param name="angleY">The angle around the vertical axis.</param>
    /// <param name="angleZ">The angle in the plane.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix Rotate(double angleX, double angleY, double angleZ)
    {
        var result = Rotate(angleZ);
        if (angleY != 0)
        {
            result = result.RotateAroundAxis(0, 1, 0, angleY);
        }

        return angleX == 0
            ? result
            : result.RotateAroundAxis(1, 0, 0, angleX);
    }

    /// <summary>Adds a rotation in the plane that turns the horizontal axis to a point.</summary>
    /// <param name="x">The horizontal position of the point.</param>
    /// <param name="y">The vertical position of the point.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix RotateToward(double x, double y)
    {
        return Rotate(Angles.ConvertToDegrees(Math.Atan2(y, x)));
    }

    /// <summary>
    /// Adds a rotation around any axis through the origin. If all three values are 0, nothing
    /// changes.
    /// </summary>
    /// <param name="x">The horizontal part of the axis.</param>
    /// <param name="y">The vertical part of the axis.</param>
    /// <param name="z">The part of the axis from back to front.</param>
    /// <param name="angle">The angle.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix RotateAroundAxis(double x, double y, double z, double angle)
    {
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        if (length == 0)
        {
            return this;
        }

        var unitX = x / length;
        var unitY = y / length;
        var unitZ = z / length;
        var sine = Angles.GetSine(angle);
        var cosine = Angles.GetCosine(angle);
        var rest = 1 - cosine;
        return Multiply(new(
            [
                (rest * unitX * unitX) + cosine, (rest * unitX * unitY) + (sine * unitZ), (rest * unitX * unitZ) - (sine * unitY), 0,
                (rest * unitX * unitY) - (sine * unitZ), (rest * unitY * unitY) + cosine, (rest * unitY * unitZ) + (sine * unitX), 0,
                (rest * unitX * unitZ) + (sine * unitY), (rest * unitY * unitZ) - (sine * unitX), (rest * unitZ * unitZ) + cosine, 0,
                0, 0, 0, 1,
            ],
            x == 0 && y == 0));
    }

    /// <summary>Adds a horizontal skew.</summary>
    /// <param name="angle">The angle that the vertical axis turns by.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix SkewX(double angle)
    {
        return Multiply(new(1, 0, Angles.GetTangent(angle), 1, 0, 0));
    }

    /// <summary>Adds a vertical skew.</summary>
    /// <param name="angle">The angle that the horizontal axis turns by.</param>
    /// <returns>The new matrix.</returns>
    public DomMatrix SkewY(double angle)
    {
        return Multiply(new(1, Angles.GetTangent(angle), 0, 1, 0, 0));
    }

    /// <summary>Adds an exchange of the left and the right side.</summary>
    /// <returns>The new matrix.</returns>
    public DomMatrix FlipX()
    {
        return Multiply(new(-1, 0, 0, 1, 0, 0));
    }

    /// <summary>Adds an exchange of the top and the bottom side.</summary>
    /// <returns>The new matrix.</returns>
    public DomMatrix FlipY()
    {
        return Multiply(new(1, 0, 0, -1, 0, 0));
    }

    /// <summary>Calculates the opposite transformation.</summary>
    /// <returns>
    /// The new matrix. If the opposite does not exist, all of its values are NaN.
    /// </returns>
    public DomMatrix Invert()
    {
        return Is2D
            ? InvertPlane()
            : InvertSpace();
    }

    /// <summary>Calculates where the transformation moves a point.</summary>
    /// <param name="point">The point.</param>
    /// <returns>The new point.</returns>
    public DomPoint TransformPoint(DomPoint point)
    {
        return new DomPoint(
            (point.X * M11) + (point.Y * M21) + (point.Z * M31) + (point.W * M41),
            (point.X * M12) + (point.Y * M22) + (point.Z * M32) + (point.W * M42),
            (point.X * M13) + (point.Y * M23) + (point.Z * M33) + (point.W * M43),
            (point.X * M14) + (point.Y * M24) + (point.Z * M34) + (point.W * M44));
    }

    /// <summary>Returns all 16 values, with the first column at the start.</summary>
    /// <returns>The values.</returns>
    public ImmutableArray<double> ToImmutableArray()
    {
        return _values;
    }

    /// <summary>Compares all values.</summary>
    /// <param name="other">The matrix to compare with.</param>
    /// <returns>
    /// True if they are equal, and if both or none of the matrices are for the plane.
    /// </returns>
    public bool Equals(DomMatrix? other)
    {
        return other is not null && Is2D == other.Is2D && HasSameValues(other);
    }

    /// <summary>Compares all values.</summary>
    /// <param name="other">The object to compare with.</param>
    /// <returns>True if the object is an equal matrix.</returns>
    public override bool Equals(object? other)
    {
        return Equals(other as DomMatrix);
    }

    /// <summary>Computes a hash code from all values.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        var code = new HashCode();
        foreach (var value in _values)
        {
            code.Add(value);
        }

        return code.ToHashCode();
    }

    /// <summary>
    /// Returns the form that style sheets use, for example <c>matrix(1, 0, 0, 1, 10, 20)</c>.
    /// </summary>
    /// <returns>The text.</returns>
    public override string ToString()
    {
        double[] planeValues = [M11, M12, M21, M22, M41, M42];
        return Is2D
            ? $"matrix({Join(planeValues)})"
            : $"matrix3d({Join(_values)})";
    }

    private static string Join(IEnumerable<double> values)
    {
        return string.Join(", ", values.Select(NumberRules.Format));
    }

    // A zero with a negative sign is equal to an ordinary one here.
    private bool HasSameValues(DomMatrix other)
    {
        return _values.AsSpan().SequenceEqual(other._values.AsSpan());
    }

    private DomMatrix InvertPlane()
    {
        var determinant = (M11 * M22) - (M12 * M21);
        return IsUsable(determinant)
            ? new DomMatrix(
                M22 / determinant,
                -M12 / determinant,
                -M21 / determinant,
                M11 / determinant,
                ((M21 * M42) - (M22 * M41)) / determinant,
                ((M12 * M41) - (M11 * M42)) / determinant)
            : CreateInvalid();
    }

    private DomMatrix InvertSpace()
    {
        var cofactors = new double[ValueCount];
        for (var column = 0; column < Size; column++)
        {
            for (var row = 0; row < Size; row++)
            {
                var sign = (column + row) % 2 == 0
                    ? 1
                    : -1;
                cofactors[(column * Size) + row] = sign * GetMinor(column, row);
            }
        }

        var determinant = 0.0;
        for (var row = 0; row < Size; row++)
        {
            determinant += _values[row] * cofactors[row];
        }

        if (!IsUsable(determinant))
        {
            return CreateInvalid();
        }

        var values = ImmutableArray.CreateBuilder<double>(ValueCount);
        for (var column = 0; column < Size; column++)
        {
            for (var row = 0; row < Size; row++)
            {
                values.Add(cofactors[(row * Size) + column] / determinant);
            }
        }

        return new DomMatrix(values.MoveToImmutable(), false);
    }

    private static bool IsUsable(double determinant)
    {
        return double.IsFinite(determinant) && determinant != 0;
    }

    private static DomMatrix CreateInvalid()
    {
        return new DomMatrix([.. Enumerable.Repeat(double.NaN, ValueCount)], false);
    }

    // The determinant of the nine values outside of a column and a row.
    private double GetMinor(int column, int row)
    {
        Span<double> values = stackalloc double[(Size - 1) * (Size - 1)];
        var count = 0;
        for (var i = 0; i < ValueCount; i++)
        {
            if (i / Size != column && i % Size != row)
            {
                values[count] = _values[i];
                count++;
            }
        }

        return (values[0] * ((values[4] * values[8]) - (values[5] * values[7])))
            - (values[1] * ((values[3] * values[8]) - (values[5] * values[6])))
            + (values[2] * ((values[3] * values[7]) - (values[4] * values[6])));
    }
}
