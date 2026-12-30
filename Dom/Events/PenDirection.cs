using System;

namespace HyperText.Dom.Events;

// The direction of a pen in the two forms that the Pointer Events standard defines. If only one form is known, the other
// one is computed with the formulas of the standard.
internal readonly struct PenDirection
{
    private const double UprightAltitude = Math.PI / 2;
    private const double QuarterTurn = Math.PI / 2;
    private const double HalfTurn = Math.PI;
    private const double ThreeQuarterTurn = 3 * Math.PI / 2;
    private const double FullTurn = 2 * Math.PI;
    private const int FlatTilt = 90;
    private const double DegreesPerHalfTurn = 180;

    public int TiltX { get; }

    public int TiltY { get; }

    public double AltitudeAngle { get; }

    public double AzimuthAngle { get; }

    public PenDirection(int? tiltX, int? tiltY, double? altitudeAngle, double? azimuthAngle)
    {
        TiltX = tiltX ?? 0;
        TiltY = tiltY ?? 0;
        AltitudeAngle = altitudeAngle ?? UprightAltitude;
        AzimuthAngle = azimuthAngle ?? 0;
        var hasTilt = tiltX is not null || tiltY is not null;
        var hasAngles = altitudeAngle is not null || azimuthAngle is not null;
        if (hasTilt && !hasAngles)
        {
            AltitudeAngle = ComputeAltitude(TiltX, TiltY);
            AzimuthAngle = ComputeAzimuth(TiltX, TiltY);
        }
        else if (hasAngles && !hasTilt)
        {
            TiltX = ComputeTiltX(AltitudeAngle, AzimuthAngle);
            TiltY = ComputeTiltY(AltitudeAngle, AzimuthAngle);
        }
    }

    private static double ComputeAltitude(int tiltX, int tiltY)
    {
        if (int.Abs(tiltX) == FlatTilt || int.Abs(tiltY) == FlatTilt)
        {
            return 0;
        }

        var radiansX = ToRadians(tiltX);
        var radiansY = ToRadians(tiltY);
        if (tiltX == 0)
        {
            return UprightAltitude - double.Abs(radiansY);
        }

        if (tiltY == 0)
        {
            return UprightAltitude - double.Abs(radiansX);
        }

        return double.Atan(1 / double.Hypot(double.Tan(radiansX), double.Tan(radiansY)));
    }

    private static double ComputeAzimuth(int tiltX, int tiltY)
    {
        if (tiltX == 0)
        {
            return int.Sign(tiltY) switch
            {
                1 => QuarterTurn,
                -1 => ThreeQuarterTurn,
                _ => 0,
            };
        }

        if (tiltY == 0)
        {
            return tiltX < 0
                ? HalfTurn
                : 0;
        }

        // A pen that lies flat in one direction does not tell anything about the other one.
        if (int.Abs(tiltX) == FlatTilt || int.Abs(tiltY) == FlatTilt)
        {
            return 0;
        }

        var azimuth = double.Atan2(double.Tan(ToRadians(tiltY)), double.Tan(ToRadians(tiltX)));
        return azimuth < 0
            ? azimuth + FullTurn
            : azimuth;
    }

    private static int ComputeTiltX(double altitude, double azimuth)
    {
        if (altitude != 0)
        {
            return ToDegrees(double.Atan(double.Cos(azimuth) / double.Tan(altitude)));
        }

        return azimuth switch
        {
            QuarterTurn or ThreeQuarterTurn => 0,
            < QuarterTurn or > ThreeQuarterTurn => FlatTilt,
            _ => -FlatTilt,
        };
    }

    private static int ComputeTiltY(double altitude, double azimuth)
    {
        if (altitude != 0)
        {
            return ToDegrees(double.Atan(double.Sin(azimuth) / double.Tan(altitude)));
        }

        return azimuth switch
        {
            0 or HalfTurn or FullTurn => 0,
            < HalfTurn => FlatTilt,
            _ => -FlatTilt,
        };
    }

    private static double ToRadians(int degrees)
    {
        return degrees * Math.PI / DegreesPerHalfTurn;
    }

    private static int ToDegrees(double radians)
    {
        return (int)double.Round(radians * DegreesPerHalfTurn / Math.PI, MidpointRounding.AwayFromZero);
    }
}
