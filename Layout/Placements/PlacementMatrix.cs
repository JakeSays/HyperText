using System.Numerics;

namespace HyperText.Layout.Placements;

// A matrix that many objects share, because everything in a box has the same one.
internal sealed class PlacementMatrix
{
    public Matrix4x4 Value { get; }

    private PlacementMatrix(Matrix4x4 value)
    {
        Value = value;
    }

    // The result is null if the matrix does not change anything. The conversion between units has
    // tiny errors.
    public static PlacementMatrix? Create(Matrix4x4 value)
    {
        const float Tolerance = 1e-6f;
        const float LengthTolerance = 1e-4f;
        var isIdentity = IsClose(value.M11, 1, Tolerance)
            && IsClose(value.M12, 0, Tolerance)
            && IsClose(value.M14, 0, Tolerance)
            && IsClose(value.M21, 0, Tolerance)
            && IsClose(value.M22, 1, Tolerance)
            && IsClose(value.M24, 0, Tolerance)
            && IsClose(value.M41, 0, LengthTolerance)
            && IsClose(value.M42, 0, LengthTolerance)
            && IsClose(value.M44, 1, Tolerance);
        return isIdentity
            ? null
            : new PlacementMatrix(value);
    }

    // Everything in the inner coordinates with both matrices one after the other
    public static PlacementMatrix? Combine(Matrix4x4 inner, PlacementMatrix? outer)
    {
        var combined = outer is null
            ? inner
            : inner * outer.Value;
        return Create(combined);
    }

    private static bool IsClose(float value, float target, float tolerance)
    {
        return float.Abs(value - target) <= tolerance;
    }
}
