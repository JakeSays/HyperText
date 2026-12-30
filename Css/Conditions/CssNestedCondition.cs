using System.Text;

namespace HyperText.Css.Conditions;

// A condition in parentheses, or in a function such as "style()".
internal sealed class CssNestedCondition : CssCondition
{
    // The name of the function, or an empty string for parentheses.
    public string Function { get; }

    public CssCondition Operand { get; }

    public CssNestedCondition(string function, CssCondition operand)
    {
        Function = function;
        Operand = operand;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(Function).Append('(');
        Operand.AppendTo(output);
        output.Append(')');
    }
}
