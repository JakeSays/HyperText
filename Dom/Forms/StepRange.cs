using System.Globalization;

namespace HyperText.Dom.Forms;

// The values that a field for numbers or dates allows: from a minimum to a maximum in steps of the
// same size. The class calculates with decimal numbers, because a step such as 0.1 is not exact in
// binary form.
internal sealed class StepRange
{
    // A larger number is not converted, because a decimal cannot contain it.
    private const double DecimalLimit = 1e28;

    private readonly decimal _base;

    // Null if any value is allowed.
    private readonly decimal? _step;

    public double? Minimum { get; }

    public double? Maximum { get; }

    public bool HasStep => _step is not null;

    public StepRange(double? minimum, double? maximum, double stepBase, double? step)
    {
        Minimum = minimum;
        Maximum = maximum;
        _base = Convert(stepBase) ?? 0;
        _step = step is { } size
            ? Convert(size)
            : null;
        if (_step == 0)
        {
            _step = null;
        }
    }

    public bool IsStepMismatch(double value)
    {
        return _step is { } step && Convert(value) is { } number && Remainder(number, step) != 0;
    }

    public bool Allows(double value)
    {
        return !(value < Minimum) && !(value > Maximum) && !IsStepMismatch(value);
    }

    // The closest allowed value that is not below the number, or not above it if the search goes
    // back. The result is null if there is none.
    public double? FindAllowed(double number, bool isForward)
    {
        var start = isForward
            ? double.Max(number, Minimum ?? number)
            : double.Min(number, Maximum ?? number);
        var result = start;
        if (_step is { } step && Convert(start) is { } value)
        {
            var rounded = isForward
                ? RoundUp(value, step)
                : RoundDown(value, step);
            result = (double)rounded!;
        }

        return result < Minimum || result > Maximum
            ? null
            : result;
    }

    // Moves a value by some steps, as the buttons of a number field do. The result is null if
    // nothing changes.
    public double? Move(double value, int stepCount)
    {
        if (_step is not { } step || Convert(value) is not { } number || stepCount == 0)
        {
            return null;
        }

        var minimum = Minimum is { } low
            ? RoundUp(Convert(low), step)
            : null;
        var maximum = Maximum is { } high
            ? RoundDown(Convert(high), step)
            : null;
        if (minimum > maximum)
        {
            return null;
        }

        // The next calculation must not leave the range of a decimal.
        if (double.Abs((double)step * stepCount) >= DecimalLimit)
        {
            return null;
        }

        decimal? moved;
        if (Remainder(number, step) == 0)
        {
            moved = number + (step * stepCount);
        }
        else
        {
            // A value between two steps first goes to the next one in the right direction.
            moved = stepCount > 0
                ? RoundUp(number, step)
                : RoundDown(number, step);
        }

        if (moved < minimum)
        {
            moved = minimum;
        }

        if (moved > maximum)
        {
            moved = maximum;
        }

        return moved is not { } result || (stepCount > 0 && result < number) || (stepCount < 0 && result > number)
            ? null
            : (double)result;
    }

    // Finds the closest allowed value, for fields that never contain another one. Of two equally
    // close values, the larger one counts.
    public double Snap(double value)
    {
        if (Minimum is { } low && Maximum is { } high && high < low)
        {
            return low;
        }

        value = Minimum is { } minimum
            ? double.Max(value, minimum)
            : value;
        value = Maximum is { } maximum
            ? double.Min(value, maximum)
            : value;
        if (_step is not { } step || Convert(value) is not { } number || Remainder(number, step) is 0)
        {
            return value;
        }

        var up = RoundUp(number, step);
        var down = RoundDown(number, step);
        var canGoUp = up is not null && (Maximum is null || (double)up <= Maximum);
        var canGoDown = down is not null && (Minimum is null || (double)down >= Minimum);
        if (canGoUp && (!canGoDown || up - number <= number - down))
        {
            return (double)up!;
        }

        return canGoDown
            ? (double)down!
            : value;
    }

    private static decimal? Convert(double number)
    {
        if (double.Abs(number) >= DecimalLimit)
        {
            return null;
        }

        // The direct conversion would round to 15 digits.
        return decimal.Parse(NumberRules.Format(number), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    // The distance from the closest step below the number.
    private decimal Remainder(decimal number, decimal step)
    {
        var remainder = (number - _base) % step;
        return remainder < 0
            ? remainder + step
            : remainder;
    }

    private decimal? RoundUp(decimal? number, decimal step)
    {
        return number is { } value && Remainder(value, step) is not 0 and var remainder
            ? value + (step - remainder)
            : number;
    }

    private decimal? RoundDown(decimal? number, decimal step)
    {
        return number is { } value
            ? value - Remainder(value, step)
            : null;
    }
}
