using System.Text;
using Std.Html.Css.Syntax;

namespace Std.Html.Css.Values;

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
