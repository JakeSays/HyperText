using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// The same image for several screens: "image-set(url(small.png) 1x, url(large.png) 2x)".
internal sealed class CssImageSetValue : CssValue
{
    public ImmutableArray<CssImageChoice> Choices { get; }

    public CssImageSetValue(ImmutableArray<CssImageChoice> choices)
    {
        Choices = choices;
    }

    public override CssValue Compute(CssValueContext context)
    {
        var choices = ImmutableArray.CreateBuilder<CssImageChoice>(Choices.Length);
        foreach (var choice in Choices)
        {
            choices.Add(new CssImageChoice(choice.Image.Compute(context), choice.Resolution.Compute(context), choice.MimeType));
        }

        return new CssImageSetValue(choices.MoveToImmutable());
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append("image-set(");
        for (var i = 0; i < Choices.Length; i++)
        {
            if (i > 0)
            {
                output.Append(", ");
            }

            Choices[i].AppendTo(output);
        }

        output.Append(')');
    }
}
