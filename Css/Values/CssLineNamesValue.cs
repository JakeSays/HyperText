using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// The names of a line between two rows or columns of a grid, such as "[start content]".
internal sealed class CssLineNamesValue : CssValue
{
    public ImmutableArray<string> Names { get; }

    public CssLineNamesValue(ImmutableArray<string> names)
    {
        Names = names;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append('[');
        for (var i = 0; i < Names.Length; i++)
        {
            if (i > 0)
            {
                output.Append(' ');
            }

            CssTextFormat.AppendIdentifier(output, Names[i]);
        }

        output.Append(']');
    }
}
