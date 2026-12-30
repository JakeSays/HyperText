using System.Collections.Immutable;
using HyperText.Dom.Forms;

namespace HyperText.Layout.Forms;

// A part of the text in a field for a date, such as the month or the sign after it.
internal sealed class DateFieldPart
{
    // The name for style sheets
    public string Name { get; }

    public string Text { get; }

    // The unit, or null for the text between two parts
    public DatePart? Unit { get; }

    // The largest number, and the number of digits that the text always has
    public int Maximum { get; }

    public int DigitCount { get; }

    // The names in place of the numbers, for example those of the months, or an empty list
    public ImmutableArray<string> Names { get; }

    // The other texts that can appear here. The part always has room for the widest one.
    public ImmutableArray<string> Alternatives { get; }

    public bool IsLiteral => Unit is null;

    // The text between two parts
    public DateFieldPart(string name, string text)
    {
        Name = name;
        Text = text;
        Names = [];
        Alternatives = [];
    }

    public DateFieldPart(string name, string text, DatePart unit, int maximum, int digitCount, ImmutableArray<string> names, ImmutableArray<string> alternatives)
        : this(name, text)
    {
        Unit = unit;
        Maximum = maximum;
        DigitCount = digitCount;
        Names = names;
        Alternatives = alternatives;
    }
}
