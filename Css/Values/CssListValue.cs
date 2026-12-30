using System;
using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// Several values in a row.
internal sealed class CssListValue : CssValue
{
    public CssListSeparator Separator { get; }

    public ImmutableArray<CssValue> Values { get; }

    public override bool IsIndependent => AreIndependent(Values);

    public CssListValue(CssListSeparator separator, ImmutableArray<CssValue> values)
    {
        Separator = separator;
        Values = values;
    }

    public override CssValue Compute(CssValueContext context)
    {
        var values = ComputeAll(Values, context);
        return values == Values
            ? this
            : new CssListValue(Separator, values);
    }

    public override void AppendTo(StringBuilder output)
    {
        AppendValues(output, Values, Separator);
    }

    public static bool AreIndependent(ImmutableArray<CssValue> values)
    {
        foreach (var value in values)
        {
            if (!value.IsIndependent)
            {
                return false;
            }
        }

        return true;
    }

    public static void AppendValues(StringBuilder output, ImmutableArray<CssValue> values, CssListSeparator separator)
    {
        var text = separator switch
        {
            CssListSeparator.Space => " ",
            CssListSeparator.Comma => ", ",
            CssListSeparator.Slash => " / ",
            _ => throw new ArgumentOutOfRangeException(nameof(separator), separator, "The separator is not defined."),
        };
        for (var i = 0; i < values.Length; i++)
        {
            if (i > 0)
            {
                output.Append(text);
            }

            values[i].AppendTo(output);
        }
    }
}
