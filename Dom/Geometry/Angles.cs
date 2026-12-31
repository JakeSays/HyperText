using System;

namespace HyperText.Dom.Geometry;

// Angles in degrees. A quarter of a turn has exact results, which the functions for radians only
// approximate.
internal static class Angles
{
    private const double HalfTurn = 180;
    private const double QuarterTurn = 90;

    public static double ConvertToRadians(double degrees)
    {
        return degrees * Math.PI / HalfTurn;
    }

    public static double ConvertToDegrees(double radians)
    {
        return radians * HalfTurn / Math.PI;
    }

    public static double GetSine(double degrees)
    {
        return (degrees / QuarterTurn % 4) switch
        {
            0 or 2 or -2 => 0,
            1 or -3 => 1,
            3 or -1 => -1,
            _ => Math.Sin(ConvertToRadians(degrees)),
        };
    }

    public static double GetCosine(double degrees)
    {
        return (degrees / QuarterTurn % 4) switch
        {
            0 => 1,
            1 or 3 or -1 or -3 => 0,
            2 or -2 => -1,
            _ => Math.Cos(ConvertToRadians(degrees)),
        };
    }

    public static double GetTangent(double degrees)
    {
        // An angle of 45 degrees is common for this one.
        return (degrees / QuarterTurn % 2) switch
        {
            0 => 0,
            0.5 or -1.5 => 1,
            1.5 or -0.5 => -1,
            _ => Math.Tan(ConvertToRadians(degrees)),
        };
    }
}
