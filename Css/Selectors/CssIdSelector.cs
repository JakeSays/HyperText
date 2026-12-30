using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector such as "#title". In quirks mode, the comparison ignores the case.
internal sealed class CssIdSelector : CssSimpleSelector
{
    public string Id { get; }

    public CssIdSelector(string id)
    {
        Id = id;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return CssSpecificity.Id;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append('#');
        CssTextFormat.AppendIdentifier(output, Id);
    }
}
