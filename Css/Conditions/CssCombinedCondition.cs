using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Conditions;

// Several conditions with "and" or "or" between them. A mix of both needs parentheses.
internal sealed class CssCombinedCondition : CssCondition
{
    // Whether all conditions have to be true. Otherwise one of them is enough.
    public bool RequiresAll { get; }

    public ImmutableArray<CssCondition> Operands { get; }

    public CssCombinedCondition(bool requiresAll, ImmutableArray<CssCondition> operands)
    {
        RequiresAll = requiresAll;
        Operands = operands;
    }

    public override void AppendTo(StringBuilder output)
    {
        var separator = RequiresAll
            ? " and "
            : " or ";
        for (var i = 0; i < Operands.Length; i++)
        {
            if (i > 0)
            {
                output.Append(separator);
            }

            Operands[i].AppendTo(output);
        }
    }
}
