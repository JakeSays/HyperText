using System.Collections.Immutable;

namespace Std.Html.Layout.Forms;

// A part of the text in a field for a date, such as the month or the sign after it.
internal sealed class DateFieldPart
{
    // The name for style sheets
    public string Name { get; }

    public string Text { get; }

    // The other texts that can appear here. The part always has room for the widest one.
    public ImmutableArray<string> Alternatives { get; }

    public bool IsLiteral => Alternatives.IsEmpty;

    public DateFieldPart(string name, string text, ImmutableArray<string> alternatives)
    {
        Name = name;
        Text = text;
        Alternatives = alternatives;
    }
}
