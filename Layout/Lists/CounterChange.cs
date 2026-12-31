using System.Collections.Generic;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// Everything that an element does to one counter: the properties "counter-reset",
// "counter-increment" and "counter-set".
internal sealed class CounterChange
{
    // The name of the counter that all list items have by default
    public const string ListItemName = "list-item";

    public string Name { get; }

    // The start of a new counter, or null if the element does not have one
    public int? Start { get; private set; }

    public int? Increment { get; private set; }

    public int? Number { get; private set; }

    // The number of a new counter, or the difference from the previous number
    public int CombinedNumber => Number ?? Step(Start ?? 0, Increment ?? 0);

    private CounterChange(string name)
    {
        Name = name;
    }

    // The changes of all counters. The result is null for nearly every element.
    public static List<CounterChange>? FindAll(ComputedStyle style)
    {
        var rare = style.Rare;
        if (rare.CounterReset is not CssListValue && rare.CounterIncrement is not CssListValue && rare.CounterSet is not CssListValue)
        {
            return null;
        }

        var changes = new List<CounterChange>();
        foreach (var value in FindValues(rare.CounterReset))
        {
            GetChange(changes, value.Name).Start = GetNumber(value);
        }

        foreach (var value in FindValues(rare.CounterIncrement))
        {
            var change = GetChange(changes, value.Name);
            change.Increment = Add(change.Increment ?? 0, GetNumber(value));
        }

        foreach (var value in FindValues(rare.CounterSet))
        {
            GetChange(changes, value.Name).Number = GetNumber(value);
        }

        return changes;
    }

    public static CounterChange? Find(List<CounterChange>? changes, string name)
    {
        return changes?.Find(change => change.Name == name);
    }

    // Numbers do not grow beyond the range of integers.
    public static int Add(int first, int second)
    {
        return (int)long.Clamp((long)first + second, int.MinValue, int.MaxValue);
    }

    // Changes the number of a counter. As the standard demands, a step that leaves the range of
    // integers does not have any effect.
    public static int Step(int number, int increment)
    {
        var result = (long)number + increment;
        return result is < int.MinValue or > int.MaxValue
            ? number
            : (int)result;
    }

    // The result of a calculation can have decimal places, but a counter only has whole numbers. A
    // half becomes the next larger number.
    public static int Round(double number)
    {
        const double Half = 0.5;
        return (int)double.Clamp(double.Floor(number + Half), int.MinValue, int.MaxValue);
    }

    private static CounterChange GetChange(List<CounterChange> changes, string name)
    {
        var change = Find(changes, name);
        if (change is null)
        {
            change = new CounterChange(name);
            changes.Add(change);
        }

        return change;
    }

    private static List<CssCounterValue> FindValues(CssValue value)
    {
        var values = new List<CssCounterValue>();
        if (value is CssListValue list)
        {
            foreach (var item in list.Values)
            {
                if (item is CssCounterValue counter)
                {
                    values.Add(counter);
                }
            }
        }

        return values;
    }

    private static int GetNumber(CssCounterValue value)
    {
        var number = value.Number switch
        {
            CssNumericValue plain => plain.Number,
            CssMathValue calculation => calculation.FindKnownNumber() ?? 0,
            _ => 0,
        };
        return Round(number);
    }
}
