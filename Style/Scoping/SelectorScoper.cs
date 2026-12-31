using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Style.Selectors;

namespace HyperText.Style.Scoping;

// Changes selectors for a document that contains another one: a "<div>" with a class stands for
// "<html>", and its only child for "<body>". Each selector gets the weight of one more class, so
// the order among the rules stays the same.
internal sealed class SelectorScoper
{
    private const string RootName = "html";
    private const string BodyName = "body";
    private const string ReplacementName = "div";

    private readonly CssClassSelector _class;
    private readonly Element? _root;
    private readonly SelectorMatcher _matcher;
    private readonly SelectorContext _context;

    public SelectorScoper(Document document, string className)
    {
        _class = new CssClassSelector(className);
        _root = document.DocumentElement;
        _matcher = new SelectorMatcher(document, new ElementStates());
        _context = new SelectorContext(document);
    }

    public void AppendTo(StringBuilder output, CssSelectorList selectors)
    {
        new CssSelectorList(Change(selectors.Selectors)).AppendTo(output);
    }

    private ImmutableArray<CssSelector> Change(ImmutableArray<CssSelector> selectors)
    {
        var output = ImmutableArray.CreateBuilder<CssSelector>();
        foreach (var selector in selectors)
        {
            var leftmost = selector.Compounds[^1];
            if (IsRoot(leftmost))
            {
                output.Add(ReplaceRoot(selector));
            }
            else if (IsBody(leftmost))
            {
                output.Add(ReplaceBody(selector));
            }
            else
            {
                output.Add(Append(ChangeArguments(selector), CreateCompound(CssCombinator.None, _class), CssCombinator.Descendant));

                // The start of a selector such as ".a p" can also be the outermost element.
                if (MatchesRoot(leftmost))
                {
                    output.Add(ReplaceRoot(selector));
                }
            }
        }

        return output.DrainToImmutable();
    }

    private static bool IsRoot(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            if (selector is CssTypeSelector { LocalName: RootName } or CssPseudoClassSelector { PseudoClass: CssPseudoClass.Root })
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsBody(CssCompoundSelector compound)
    {
        foreach (var selector in compound.Selectors)
        {
            if (selector is CssTypeSelector { LocalName: BodyName })
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesRoot(CssCompoundSelector compound)
    {
        return _root is not null && _matcher.MatchesWithPseudoElement(new CssSelector([compound], default), _root, _context);
    }

    // "html body p" becomes "div.scope > div p".
    private CssSelector ReplaceRoot(CssSelector selector)
    {
        var compounds = ChangeArguments(selector).Compounds.ToBuilder();
        var last = compounds.Count - 1;
        compounds[last] = ReplaceRoot(compounds[last]);
        if (last > 0 && IsBody(compounds[last - 1]) && compounds[last - 1].Combinator is CssCombinator.Descendant or CssCombinator.Child)
        {
            compounds[last - 1] = ReplaceType(compounds[last - 1], BodyName).ChangeCombinator(CssCombinator.Child);
        }

        return new CssSelector(compounds.DrainToImmutable(), selector.Range);
    }

    // "body p" becomes ".scope > div p".
    private CssSelector ReplaceBody(CssSelector selector)
    {
        var compounds = ChangeArguments(selector).Compounds.ToBuilder();
        compounds[^1] = ReplaceType(compounds[^1], BodyName);
        return Append(new CssSelector(compounds.DrainToImmutable(), selector.Range), CreateCompound(CssCombinator.None, _class), CssCombinator.Child);
    }

    // The type stays at the start, and ":root" has the weight of a class.
    private CssCompoundSelector ReplaceRoot(CssCompoundSelector compound)
    {
        var selectors = new List<CssSimpleSelector>();
        foreach (var selector in compound.Selectors)
        {
            var replacement = selector switch
            {
                CssTypeSelector { LocalName: RootName } => new CssTypeSelector(null, null, ReplacementName, false),
                CssPseudoClassSelector { PseudoClass: CssPseudoClass.Root } => _class,
                _ => selector,
            };
            selectors.Add(replacement);
        }

        return AddClass(new CssCompoundSelector([.. selectors], compound.Combinator, compound.IsImplicit));
    }

    private static CssCompoundSelector ReplaceType(CssCompoundSelector compound, string name)
    {
        var selectors = new List<CssSimpleSelector>();
        foreach (var selector in compound.Selectors)
        {
            var isType = selector is CssTypeSelector { LocalName: { } localName } && localName == name;
            var newSelector = isType
                ? new CssTypeSelector(null, null, ReplacementName, false)
                : selector;
            selectors.Add(newSelector);
        }

        return new CssCompoundSelector([.. selectors], compound.Combinator, compound.IsImplicit);
    }

    // The class goes behind the type, because nothing but a pseudo-class can be behind a
    // pseudo-element.
    private CssCompoundSelector AddClass(CssCompoundSelector compound)
    {
        var index = compound.Selectors is [CssTypeSelector, ..]
            ? 1
            : 0;
        return new CssCompoundSelector(compound.Selectors.Insert(index, _class), compound.Combinator, compound.IsImplicit);
    }

    private static CssCompoundSelector CreateCompound(CssCombinator combinator, CssSimpleSelector selector)
    {
        return new CssCompoundSelector([selector], combinator);
    }

    // Puts a compound in front of a selector.
    private static CssSelector Append(CssSelector selector, CssCompoundSelector start, CssCombinator combinator)
    {
        var compounds = selector.Compounds.ToBuilder();
        compounds[^1] = compounds[^1].ChangeCombinator(combinator);
        compounds.Add(start);
        return new CssSelector(compounds.DrainToImmutable(), selector.Range);
    }

    // The two elements can also be in an argument, such as ":is(html, body)".
    private CssSelector ChangeArguments(CssSelector selector)
    {
        var compounds = selector.Compounds.ToBuilder();
        for (var i = 0; i < compounds.Count; i++)
        {
            compounds[i] = ChangeArguments(compounds[i]);
        }

        return new CssSelector(compounds.DrainToImmutable(), selector.Range);
    }

    private CssCompoundSelector ChangeArguments(CssCompoundSelector compound)
    {
        var selectors = compound.Selectors;
        for (var i = 0; i < selectors.Length; i++)
        {
            if (selectors[i] is not CssPseudoClassSelector { Selectors: { } arguments } pseudoClass || !ContainsRoots(arguments))
            {
                continue;
            }

            var changedArguments = new CssSelectorList(ImmutableArray.CreateRange(arguments.Selectors, ChangeArgument));
            var changedSelector = pseudoClass.Formula is { } formula
                ? new CssPseudoClassSelector(pseudoClass.PseudoClass, pseudoClass.Name, formula, changedArguments)
                : new CssPseudoClassSelector(pseudoClass.PseudoClass, pseudoClass.Name, changedArguments);
            selectors = selectors.SetItem(i, changedSelector);
        }

        return selectors == compound.Selectors
            ? compound
            : new CssCompoundSelector(selectors, compound.Combinator, compound.IsImplicit);
    }

    private static bool ContainsRoots(CssSelectorList selectors)
    {
        foreach (var selector in selectors.Selectors)
        {
            if (IsRoot(selector.Compounds[^1]) || IsBody(selector.Compounds[^1]))
            {
                return true;
            }
        }

        return false;
    }

    private CssSelector ChangeArgument(CssSelector selector)
    {
        if (IsRoot(selector.Compounds[^1]))
        {
            return ReplaceRoot(selector);
        }

        return IsBody(selector.Compounds[^1])
            ? ReplaceBody(selector)
            : selector;
    }
}
