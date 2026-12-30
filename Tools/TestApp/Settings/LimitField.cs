using System;
using Avalonia.Controls;

namespace HyperText.TestApp.Settings;

// The field for one of the limits. If it is empty, the limit has its earlier value.
internal sealed class LimitField
{
    private readonly long _value;

    public NumericUpDown Control { get; }

    public int Count => (int)long.Min(Size, int.MaxValue);

    public long Size => (long)(Control.Value ?? _value);

    public TimeSpan Time => TimeSpan.FromMilliseconds(Size);

    public LimitField(long value)
    {
        _value = value;
        Control = new NumericUpDown { Value = value, Minimum = 1, Maximum = long.MaxValue, FormatString = "0" };
    }
}
