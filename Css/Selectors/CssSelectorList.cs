using System.Collections.Immutable;
using System.Text;

namespace Std.Html.Css.Selectors;

// Selectors that are separated by commas. The list can be empty in ":is()", which does not match anything then.
internal sealed class CssSelectorList
{
    public ImmutableArray<CssSelector> Selectors { get; }

    public CssNestingKind NestingKind
    {
        get
        {
            var kind = CssNestingKind.None;
            foreach (var selector in Selectors)
            {
                if (selector.NestingKind > kind)
                {
                    kind = selector.NestingKind;
                }
            }

            return kind;
        }
    }

    public CssSelectorList(ImmutableArray<CssSelector> selectors)
    {
        Selectors = selectors;
    }

    // The weight of the heaviest selector, whether that one matches or not.
    public CssSpecificity GetMaximumSpecificity(CssSpecificity parentSpecificity)
    {
        var maximum = CssSpecificity.Zero;
        foreach (var selector in Selectors)
        {
            maximum = CssSpecificity.Max(maximum, selector.GetSpecificity(parentSpecificity));
        }

        return maximum;
    }

    public void AppendTo(StringBuilder output)
    {
        for (var i = 0; i < Selectors.Length; i++)
        {
            if (i > 0)
            {
                output.Append(", ");
            }

            Selectors[i].AppendTo(output);
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
