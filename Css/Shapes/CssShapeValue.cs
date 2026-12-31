using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A shape of lines and curves whose coordinates can be percentages, such as "shape(from 0 0, line
// to 100% 50%, close)".
internal sealed class CssShapeValue : CssValue
{
    public CssPairValue Start { get; }

    public ImmutableArray<CssShapeCommand> Commands { get; }

    // Whether an area inside of two parts of the line is outside of the shape.
    public bool IsEvenOdd { get; }

    public CssShapeValue(CssPairValue start, ImmutableArray<CssShapeCommand> commands, bool isEvenOdd)
    {
        Start = start;
        Commands = commands;
        IsEvenOdd = isEvenOdd;
    }

    public override CssValue Compute(CssValueContext context)
    {
        return new CssShapeValue(
            (CssPairValue)PositionValues.ConvertPoint(Start.Compute(context)),
            ImmutableArray.CreateRange(Commands, command => command.Compute(context)),
            IsEvenOdd);
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("shape(");
        if (IsEvenOdd)
        {
            output.Append("evenodd ");
        }

        output.Append("from ");
        Start.AppendTo(output);
        foreach (var command in Commands)
        {
            output.Append(", ");
            command.AppendTo(output);
        }

        output.Append(')');
    }
}
