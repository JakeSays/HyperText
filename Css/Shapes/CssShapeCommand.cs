using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Shapes;

// A part of "shape()", such as "line to 10px 20px".
internal sealed class CssShapeCommand
{
    public static readonly CssShapeCommand Close = new('Z', null);

    // The letter of the same command in a path. A lowercase one means that the end relates to the
    // start.
    public char Letter { get; }

    // The end of the command: a pair, or a single place for a horizontal or vertical line. Only
    // "close" does not have one.
    public CssValue? End { get; }

    // The points that bend a curve
    public ImmutableArray<CssShapePoint> ControlPoints { get; }

    public CssShapeArc? Arc { get; }

    public bool IsRelative => char.IsAsciiLetterLower(Letter);

    public CssShapeCommand(char letter, CssValue? end, ImmutableArray<CssShapePoint>? controlPoints = null, CssShapeArc? arc = null)
    {
        Letter = letter;
        End = end;
        ControlPoints = controlPoints ?? [];
        Arc = arc;
    }

    public CssShapeCommand Compute(CssValueContext context)
    {
        return End is null
            ? this
            : new CssShapeCommand(
                Letter,
                ComputeEnd(End.Compute(context)),
                ImmutableArray.CreateRange(ControlPoints, point => point.Compute(context)),
                Arc?.Compute(context));
    }

    public void AppendTo(StringBuilder output)
    {
        output.Append(char.ToUpperInvariant(Letter) switch
        {
            'Z' => "close",
            'M' => "move",
            'L' => "line",
            'H' => "hline",
            'V' => "vline",
            'C' or 'Q' => "curve",
            'S' or 'T' => "smooth",
            'A' => "arc",
            _ => throw new InvalidOperationException($"The command '{Letter}' is not defined."),
        });
        if (End is null)
        {
            return;
        }

        var destination = IsRelative
            ? " by "
            : " to ";
        output.Append(destination);
        End.AppendTo(output);
        for (var i = 0; i < ControlPoints.Length; i++)
        {
            var separator = i == 0
                ? " with "
                : " / ";
            output.Append(separator);
            ControlPoints[i].AppendTo(output, IsRelative);
        }

        Arc?.AppendTo(output);
    }

    private static CssValue ComputeEnd(CssValue end)
    {
        const double FullPercentage = 100;
        return end switch
        {
            CssPairValue point => PositionValues.ConvertPoint(point),
            CssKeywordValue { Keyword: CssValueKeyword.XStart or CssValueKeyword.YStart } => CssNumericValue.Create(0, CssUnit.Percentage),
            CssKeywordValue { Keyword: CssValueKeyword.XEnd or CssValueKeyword.YEnd } => CssNumericValue.Create(FullPercentage, CssUnit.Percentage),
            _ => PositionValues.ConvertAxis(end),
        };
    }
}
