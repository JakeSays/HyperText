using System.Text;

namespace Std.Html.Css.Conditions;

internal sealed class CssNotCondition : CssCondition
{
    public CssCondition Operand { get; }

    public CssNotCondition(CssCondition operand)
    {
        Operand = operand;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("not ");
        Operand.AppendTo(output);
    }
}
