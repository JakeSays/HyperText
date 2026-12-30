using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A selector such as ".button". In quirks mode, the comparison ignores the case.
internal sealed class CssClassSelector : CssSimpleSelector
{
    public string ClassName { get; }

    public CssClassSelector(string className)
    {
        ClassName = className;
    }

    public override CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        return CssSpecificity.Class;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append('.');
        CssTextFormat.AppendIdentifier(output, ClassName);
    }
}
