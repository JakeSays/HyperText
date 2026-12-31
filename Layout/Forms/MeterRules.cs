using HyperText.Dom.Elements;

namespace HyperText.Layout.Forms;

// The rules of the HTML standard for the color and the length of a "meter" element.
internal static class MeterRules
{
    public static double FindFraction(MeterElement meter)
    {
        var length = meter.Maximum - meter.Minimum;
        return length > 0
            ? (meter.Value - meter.Minimum) / length
            : 0;
    }

    // The low and the high values are the ends of three ranges. The one with the best value is
    // good.
    public static MeterRegion FindRegion(MeterElement meter)
    {
        var value = meter.Value;
        if (meter.Optimum < meter.Low)
        {
            // The lower the better.
            if (value <= meter.Low)
            {
                return MeterRegion.Good;
            }

            return value <= meter.High
                ? MeterRegion.Middle
                : MeterRegion.Bad;
        }

        if (meter.High < meter.Optimum)
        {
            // The higher the better.
            if (meter.High <= value)
            {
                return MeterRegion.Good;
            }

            return meter.Low <= value
                ? MeterRegion.Middle
                : MeterRegion.Bad;
        }

        return meter.Low <= value && value <= meter.High
            ? MeterRegion.Good
            : MeterRegion.Middle;
    }
}
