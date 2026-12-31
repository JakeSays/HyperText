using System.Text;

namespace HyperText.Css.Conditions;

// Something in parentheses that a later version of CSS can define. Until then it is neither true
// nor false.
internal sealed class CssUnknownCondition : CssCondition
{
    // The text in the source, with the parentheses.
    public string Text { get; }

    public CssUnknownCondition(string text)
    {
        Text = text;
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(Text);
    }
}
