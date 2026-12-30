using System.Text;

namespace HyperText.Css.Selectors;

// An argument of ":is()" or ":where()" that is not valid but contains "&" or ":scope". It never matches, but the selector
// still counts as one that refers to its parent.
internal sealed class CssInvalidSelector : CssSimpleSelector
{
    public string Text { get; }

    public override CssNestingKind NestingKind { get; }

    public CssInvalidSelector(string text, CssNestingKind nestingKind)
    {
        Text = text;
        NestingKind = nestingKind;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return CssSpecificity.Zero;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(Text);
    }
}
