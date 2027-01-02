using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The text of a counter: "counter(chapter, upper-roman)", or "counters(item, '.')" for those of all
// levels.
internal sealed class CssCounterTextValue : CssValue
{
    public string Name { get; }

    // The text between the numbers of the levels. It is null if only the innermost number appears.
    public string? Separator { get; }

    // The name of a counter style, or the function "symbols()".
    public CssValue Style { get; }

    public CssCounterTextValue(string name, string? separator, CssValue style)
    {
        Name = name;
        Separator = separator;
        Style = style;
    }

    public override void AppendTo(StringBuilder output)
    {
        // Chromium handles an empty separator like a missing one.
        var hasSeparator = !string.IsNullOrEmpty(Separator);
        var prefix = hasSeparator
            ? "counters("
            : "counter(";
        output.Append(prefix);
        CssTextFormat.AppendIdentifier(output, Name);
        if (hasSeparator)
        {
            output.Append(", ");
            CssTextFormat.AppendString(output, Separator);
        }

        if (Style is not CssIdentifierValue { Name: "decimal" })
        {
            output.Append(", ");
            Style.AppendTo(output);
        }

        output.Append(')');
    }
}
