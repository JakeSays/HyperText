using System.Numerics;

namespace HyperText.Layout.Geometry;

// Calculations with straight lines, each of which is defined by two points
internal static class Lines
{
    private const float ParallelTolerance = 1e-6f;

    // The point where two infinite lines cross each other, or null if they are parallel
    public static Vector2? Cross(Vector2 firstStart, Vector2 firstEnd, Vector2 secondStart, Vector2 secondEnd)
    {
        var first = firstEnd - firstStart;
        var second = secondEnd - secondStart;
        var determinant = FindDeterminant(first, second);
        return float.Abs(determinant) < ParallelTolerance
            ? null
            : firstStart + (first * (FindDeterminant(secondStart - firstStart, second) / determinant));
    }

    // The same, but the point has to be between the ends of at least one of the lines
    public static Vector2? CrossOnSegment(Vector2 firstStart, Vector2 firstEnd, Vector2 secondStart, Vector2 secondEnd)
    {
        var first = firstEnd - firstStart;
        var second = secondEnd - secondStart;
        var determinant = FindDeterminant(first, second);
        if (float.Abs(determinant) < ParallelTolerance)
        {
            return null;
        }

        var distance = secondStart - firstStart;
        var firstPosition = FindDeterminant(distance, second) / determinant;
        if (firstPosition is >= 0 and <= 1)
        {
            return firstStart + (first * firstPosition);
        }

        var secondPosition = FindDeterminant(distance, first) / determinant;
        return secondPosition is >= 0 and <= 1
            ? secondStart + (second * secondPosition)
            : null;
    }

    // The value is positive if the second vector points to the right of the first one, on a screen
    // where y grows downward.
    public static float FindDeterminant(Vector2 first, Vector2 second)
    {
        return (first.X * second.Y) - (first.Y * second.X);
    }
}
