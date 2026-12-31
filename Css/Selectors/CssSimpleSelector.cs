using System.Text;

namespace HyperText.Css.Selectors;

// A single condition for an element, such as a class.
internal abstract class CssSimpleSelector
{
    // Whether the condition refers to the parent rule or to the start of a scope. This includes
    // selectors in arguments.
    public virtual CssNestingKind NestingKind => CssNestingKind.None;

    // The argument is the weight of "&", which depends on the rule outside of the one with this
    // selector.
    public abstract CssSpecificity GetSpecificity(CssSpecificity parentSpecificity);

    // Appends the form that the CSS Object Model defines.
    public abstract void AppendTo(StringBuilder output);

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
