using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Math;

// The number of an element among its siblings, or the count of all of them.
internal sealed class CssMathSibling : CssMathNode
{
    public bool IsCount { get; }

    public override CssUnit Unit => CssUnit.Number;

    public override bool IsFunction => true;

    public override bool DependsOnElement => true;

    public override bool IsIndependent => false;

    public CssMathSibling(bool isCount)
        : base(CssMathCategory.Number)
    {
        IsCount = isCount;
    }

    public override double? FindKnownNumber()
    {
        return null;
    }

    public override CssMathNode Compute(CssValueContext context)
    {
        var number = IsCount
            ? context.SiblingCount
            : context.SiblingIndex;
        return CssMathNumber.Create(number, CssUnit.Number);
    }

    public override double Evaluate(CssMathInputs inputs)
    {
        return CssMathFunctions.NotANumber;
    }

    public override void AppendTo(StringBuilder output)
    {
        var text = IsCount
            ? "sibling-count()"
            : "sibling-index()";
        output.Append(text);
    }
}
