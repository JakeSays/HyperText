using System.Text;

namespace HyperText.Css.Conditions;

// A part of the condition of "@media", "@container" or "if()". The style engine finds out whether
// it is true.
internal abstract class CssCondition
{
    public abstract void AppendTo(StringBuilder output);

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
