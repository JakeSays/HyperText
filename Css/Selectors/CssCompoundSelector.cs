using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Selectors;

// All conditions for one element, such as "a.button:hover".
internal sealed class CssCompoundSelector
{
    public ImmutableArray<CssSimpleSelector> Selectors { get; }

    // The relation to the compound on the left.
    public CssCombinator Combinator { get; }

    // Whether the parser added this compound, because a nested selector always starts at the parent
    // rule or the scope.
    public bool IsImplicit { get; }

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

    public CssCompoundSelector(ImmutableArray<CssSimpleSelector> selectors, CssCombinator combinator, bool isImplicit = false)
    {
        Selectors = selectors;
        Combinator = combinator;
        IsImplicit = isImplicit;
    }

    public CssCompoundSelector ChangeCombinator(CssCombinator combinator)
    {
        return new CssCompoundSelector(Selectors, combinator, IsImplicit);
    }

    public CssSpecificity GetSpecificity(CssSpecificity parentSpecificity)
    {
        var sum = CssSpecificity.Zero;
        foreach (var selector in Selectors)
        {
            // An implicit ":scope" does not count, but an implicit "&" does.
            if (!IsImplicit || selector is CssNestingSelector)
            {
                sum += selector.GetSpecificity(parentSpecificity);
            }
        }

        return sum;
    }

    public void AppendTo(StringBuilder output)
    {
        foreach (var selector in Selectors)
        {
            selector.AppendTo(output);
        }
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }
}
