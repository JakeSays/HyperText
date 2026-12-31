using System.Text;

namespace HyperText.Css.Conditions;

// A condition whose result the parser already knows: "supports()" and "else" in the function
// "if()".
internal sealed class CssKnownCondition : CssCondition
{
    public bool IsTrue { get; }

    public CssKnownCondition(bool isTrue)
    {
        IsTrue = isTrue;
    }

    // The function "if()" is only kept as text, so this is just for tests and logs.
    public override void AppendTo(StringBuilder output)
    {
        var text = IsTrue
            ? "true"
            : "false";
        output.Append(text);
    }
}
