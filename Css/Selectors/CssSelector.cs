using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;

namespace HyperText.Css.Selectors;

// A complete selector, such as "table > tbody tr.odd".
internal sealed class CssSelector
{
    // From right to left. Matching starts with the element itself, which the rightmost compound
    // describes.
    public ImmutableArray<CssCompoundSelector> Compounds { get; }

    // The place in the style sheet.
    public CssSourceRange Range { get; }

    // In ":has(> a)", the selector relates to the element with the ":has()". The leftmost compound
    // then has a combinator too.
    public bool IsRelative => Compounds[^1].Combinator is not CssCombinator.None;

    // Whether the selector finds a part of an element, such as "p::before".
    public bool HasPseudoElement
    {
        get
        {
            foreach (var selector in Compounds[0].Selectors)
            {
                if (selector is CssPseudoElementSelector)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public CssNestingKind NestingKind
    {
        get
        {
            var kind = CssNestingKind.None;
            foreach (var compound in Compounds)
            {
                if (compound.NestingKind > kind)
                {
                    kind = compound.NestingKind;
                }
            }

            return kind;
        }
    }

    public CssSelector(ImmutableArray<CssCompoundSelector> compounds, CssSourceRange range)
    {
        Compounds = compounds;
        Range = range;
    }

    public CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        var sum = CssSpecificity.Zero;
        foreach (var compound in Compounds)
        {
            sum += compound.GetSpecificity(parentSpecificity);
        }

        return sum;
    }

    // An implicit ":scope" is not a part of the text. The rest then appears as a relative selector.
    public void AppendTo(StringBuilder output)
    {
        var last = Compounds.Length - 1;
        if (Compounds[last] is { IsImplicit: true, NestingKind: CssNestingKind.Scope })
        {
            last--;
        }

        for (var i = last; i >= 0; i--)
        {
            AppendCombinator(output, Compounds[i].Combinator, i == last);
            Compounds[i].AppendTo(output);
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }

    private static void AppendCombinator(StringBuilder output, CssCombinator combinator, bool isAtStart)
    {
        var text = combinator switch
        {
            CssCombinator.Descendant => " ",
            CssCombinator.Child => " > ",
            CssCombinator.NextSibling => " + ",
            CssCombinator.SubsequentSibling => " ~ ",
            CssCombinator.None or CssCombinator.Part or CssCombinator.SlottedElement or CssCombinator.InnerElement => "",
            _ => throw new ArgumentOutOfRangeException(nameof(combinator), combinator, "The combinator is not defined."),
        };
        var visibleText = isAtStart
            ? text.TrimStart()
            : text;
        output.Append(visibleText);
    }
}
