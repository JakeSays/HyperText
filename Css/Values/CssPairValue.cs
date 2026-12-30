using System.Text;

namespace HyperText.Css.Values;

// Two values that belong together, such as a horizontal and a vertical one.
internal sealed class CssPairValue : CssValue
{
    public CssValue First { get; }

    public CssValue Second { get; }

    // Whether the text always contains both values, even if they are equal.
    public bool KeepsIdentical { get; }

    public CssPairValue(CssValue first, CssValue second, bool keepsIdentical = false)
    {
        First = first;
        Second = second;
        KeepsIdentical = keepsIdentical;
    }

    public override CssValue Compute(CssValueContext context)
    {
        var first = First.Compute(context);
        var second = Second.Compute(context);
        return first == First && second == Second
            ? this
            : new CssPairValue(first, second, KeepsIdentical);
    }

    public override void AppendTo(StringBuilder output)
    {
        var start = output.Length;
        First.AppendTo(output);
        var end = output.Length;
        output.Append(' ');
        Second.AppendTo(output);
        if (!KeepsIdentical && output.ToString(start, end - start) == output.ToString(end + 1, output.Length - end - 1))
        {
            output.Length = end;
        }
    }
}
