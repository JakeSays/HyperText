using System.Text;

namespace HyperText.Css.Selectors;

// The selector "&", which stands for the elements of the parent rule. Outside of such a rule, it
// means the same as ":scope".
internal sealed class CssNestingSelector : CssSimpleSelector
{
    public override CssNestingKind NestingKind => CssNestingKind.Rule;

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return parentSpecificity;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append('&');
    }
}
