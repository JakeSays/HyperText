using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Values;

// A name that the author chose, such as the name of an animation. The case matters.
internal sealed class CssIdentifierValue : CssValue
{
    public string Name { get; }

    public CssIdentifierValue(string name)
    {
        Name = name;
    }

    public override void AppendTo(StringBuilder output)
    {
        CssTextFormat.AppendIdentifier(output, Name);
    }
}
