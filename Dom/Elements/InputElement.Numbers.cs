using System;
using Std.Html.Dom.Forms;

namespace Std.Html.Dom.Elements;

// Values that stand for a number or a date.
public sealed partial class InputElement
{
    private const double DefaultMinimumOfRange = 0;
    private const double DefaultMaximumOfRange = 100;
    private const string AnyStep = "any";

    // The Monday before the first day of 1970, where the first week starts.
    private const long FirstWeek = -3 * DateRules.MillisecondsPerDay;

    /// <summary>
    /// The value as a number, or <see cref="double.NaN" /> if it does not stand for one. A date counts in milliseconds
    /// since the beginning of 1970, a time since midnight, and a month in months since January 1970.
    /// </summary>
    /// <exception cref="DomException">The type of the field does not stand for a number.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The new value is infinite.</exception>
    public double ValueAsNumber
    {
        get => FieldRules.IsNumeric(FieldKind) && FieldRules.ConvertToNumber(FieldKind, Value) is { } number
            ? number
            : double.NaN;
        set
        {
            RequireNumeric();
            if (double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "The number must be finite.");
            }

            Value = double.IsNaN(value)
                ? ""
                : FieldRules.ConvertToText(FieldKind, value);
        }
    }

    /// <summary>
    /// The value as a date in UTC, or null. A month stands for its first day, a week for its Monday, and a time for that
    /// time on the first day of 1970. Dates after the year 9999 are only available from <see cref="ValueAsNumber" />.
    /// </summary>
    /// <exception cref="DomException">The type of the field is not a date, month, week or time.</exception>
    public DateTime? ValueAsDate
    {
        get
        {
            if (!HasDateValue || FieldRules.ConvertToNumber(FieldKind, Value) is not { } number)
            {
                return null;
            }

            var time = FieldKind is FieldKind.Month
                ? DateRules.GetStartOfMonth((long)number)
                : (long)number;
            return time <= (DateTime.MaxValue - DateTime.UnixEpoch).TotalMilliseconds
                ? DateTime.UnixEpoch.AddMilliseconds(time)
                : null;
        }

        set
        {
            if (!HasDateValue)
            {
                throw new DomException(DomErrorKind.InvalidState, "A field of this type does not contain a date.");
            }

            if (value is not { } date)
            {
                Value = "";
                return;
            }

            var time = (long)double.Floor((date - DateTime.UnixEpoch).TotalMilliseconds);
            Value = FieldRules.ConvertToText(FieldKind, FieldKind is FieldKind.Month
                ? DateRules.GetMonth(time)
                : time);
        }
    }

    // Where the button of a slider is, from 0 to 1.
    internal double SliderPosition
    {
        get
        {
            var range = CreateStepRange();
            var minimum = range.Minimum ?? DefaultMinimumOfRange;
            var maximum = range.Maximum ?? DefaultMaximumOfRange;
            return maximum > minimum
                ? double.Clamp((ValueAsNumber - minimum) / (maximum - minimum), 0, 1)
                : 0;
        }
    }

    // Whether the user can also choose the seconds of a time. Usually, a time only consists of the hour and the minute.
    internal bool CountsSeconds => HasRemainder(DateRules.MillisecondsPerMinute);

    internal bool CountsMilliseconds => HasRemainder(DateRules.MillisecondsPerSecond);

    // A local time does not stand for a certain moment.
    private bool HasDateValue => FieldKind is FieldKind.Date or FieldKind.Month or FieldKind.Week or FieldKind.Time;

    /// <summary>Increases the value by some steps, as far as the <c>max</c> attribute allows.</summary>
    /// <param name="count">The number of steps.</param>
    /// <exception cref="DomException">
    /// The type of the field does not stand for a number, or the <c>step</c> attribute allows any value.
    /// </exception>
    public void StepUp(int count = 1)
    {
        MoveBySteps(count);
    }

    /// <summary>Decreases the value by some steps, as far as the <c>min</c> attribute allows.</summary>
    /// <param name="count">The number of steps.</param>
    /// <exception cref="DomException">
    /// The type of the field does not stand for a number, or the <c>step</c> attribute allows any value.
    /// </exception>
    public void StepDown(int count = 1)
    {
        MoveBySteps(-count);
    }

    // Whether the value, the first value or the step is not a multiple of the unit.
    private bool HasRemainder(long unit)
    {
        var number = FieldRules.ConvertToNumber(FieldKind, Value) ?? 0;
        var minimum = GetLimit(HtmlAttribute.Min) ?? 0;
        var step = GetStep(FieldKind) ?? 0;
        return number % unit != 0 || minimum % unit != 0 || step % unit != 0;
    }

    private void MoveBySteps(int count)
    {
        RequireNumeric();
        var range = CreateStepRange();
        if (!range.HasStep)
        {
            throw new DomException(DomErrorKind.InvalidState, "The field allows any value, so it does not have steps.");
        }

        var number = FieldRules.ConvertToNumber(FieldKind, Value) ?? 0;
        if (range.Move(number, count) is { } moved)
        {
            Value = FieldRules.ConvertToText(FieldKind, moved);
        }
    }

    private void RequireNumeric()
    {
        if (!FieldRules.IsNumeric(FieldKind))
        {
            throw new DomException(DomErrorKind.InvalidState, "A field of this type does not contain a number.");
        }
    }

    private double? GetLimit(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is { } text
            ? FieldRules.ConvertToNumber(FieldKind, text)
            : null;
    }

    private StepRange CreateStepRange()
    {
        var kind = FieldKind;
        var minimum = GetLimit(HtmlAttribute.Min);
        var maximum = GetLimit(HtmlAttribute.Max);
        var stepBase = minimum ?? GetLimit(HtmlAttribute.Value) ?? (kind is FieldKind.Week
            ? FirstWeek
            : 0);
        if (kind is FieldKind.Range)
        {
            minimum ??= DefaultMinimumOfRange;
            maximum ??= DefaultMaximumOfRange;
        }

        return new StepRange(minimum, maximum, stepBase, GetStep(kind));
    }

    // The unit of the "step" attribute depends on the type: days, weeks, seconds, months or numbers.
    private double? GetStep(FieldKind kind)
    {
        var unit = kind switch
        {
            FieldKind.Date => DateRules.MillisecondsPerDay,
            FieldKind.Week => DateRules.MillisecondsPerWeek,
            FieldKind.Time or FieldKind.LocalDateTime => DateRules.MillisecondsPerSecond,
            _ => 1,
        };
        var defaultStep = kind is FieldKind.Time or FieldKind.LocalDateTime
            ? DateRules.MillisecondsPerMinute
            : unit;
        var text = GetAttribute(HtmlAttribute.Step);
        if (text is null)
        {
            return defaultStep;
        }

        if (AsciiLetters.AreEqualIgnoringCase(text, AnyStep))
        {
            return null;
        }

        return NumberRules.ParseNumber(text) is { } step and > 0
            ? step * unit
            : defaultStep;
    }

    // A slider always has a value between its ends. If the value is not valid, it is in the middle.
    private string LimitToRange(string value)
    {
        var range = CreateStepRange();
        var minimum = range.Minimum ?? DefaultMinimumOfRange;
        var maximum = range.Maximum ?? DefaultMaximumOfRange;
        if (value is "")
        {
            var middle = maximum < minimum
                ? minimum
                : minimum + ((maximum - minimum) / 2);
            return NumberRules.Format(range.Snap(middle));
        }

        // A number that is allowed already keeps its form, such as "1.0".
        var number = NumberRules.ParseNumber(value)!.Value;
        var allowed = range.Snap(number);
        return allowed.Equals(number)
            ? value
            : NumberRules.Format(allowed);
    }
}
