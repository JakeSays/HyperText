using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A function whose arguments are simple values, such as "translate(10px, 20px)".
internal sealed class CssFunctionValue : CssValue
{
    public CssValueKeyword Name { get; }

    public ImmutableArray<CssValue> Arguments { get; }

    public CssListSeparator Separator { get; }

    public override bool IsIndependent => CssListValue.AreIndependent(Arguments);

    public CssFunctionValue(CssValueKeyword name, ImmutableArray<CssValue> arguments, CssListSeparator separator = CssListSeparator.Comma)
    {
        Name = name;
        Arguments = arguments;
        Separator = separator;
    }

    public override CssValue Compute(CssValueContext context)
    {
        const double FullPercentage = 100;
        var arguments = ComputeAll(Arguments, context);
        if (IsFilterAmount(Name) && arguments is [CssNumericValue { IsPercentage: true } percentage])
        {
            arguments = [CssNumericValue.Create(percentage.Number / FullPercentage, CssUnit.Number)];
        }

        return arguments == Arguments
            ? this
            : new CssFunctionValue(Name, arguments, Separator);
    }

    // The filters whose argument is a number or a percentage. The computed value always is a
    // number.
    private static bool IsFilterAmount(CssValueKeyword name)
    {
        return name is
            CssValueKeyword.Brightness or
            CssValueKeyword.Contrast or
            CssValueKeyword.Grayscale or
            CssValueKeyword.Invert or
            CssValueKeyword.Opacity or
            CssValueKeyword.Saturate or
            CssValueKeyword.Sepia;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(CssValueKeywords.GetText(Name)).Append('(');
        CssListValue.AppendValues(output, Arguments, Separator);
        output.Append(')');
    }
}
