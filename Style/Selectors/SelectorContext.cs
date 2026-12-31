using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// What a selector relates to besides the element: the tree of its style sheet, the rule around it
// and the scope.
internal sealed class SelectorContext
{
    // The document or shadow root that the style sheet belongs to. Selectors do not see the
    // elements of other trees. This is null for a style sheet that applies to every document.
    public ContainerNode? Tree { get; }

    // The selectors of the rule around this one, which "&" stands for. They have a context of their
    // own.
    public CssSelectorList? Parents { get; }

    public SelectorContext? Outer { get; }

    // The weight of "&", which is that of the heaviest selector of the rule around this one.
    public CssSpecificity ParentSpecificity { get; }

    // The element that ":scope" stands for. If it is null, that is the root of the document or the
    // host of the shadow tree.
    public Element? Scope { get; }

    public SelectorContext(ContainerNode? tree, Element? scope = null)
    {
        Tree = tree;
        Scope = scope;
    }

    private SelectorContext(ContainerNode? tree, CssSelectorList? parents, SelectorContext? outer, CssSpecificity parentSpecificity, Element? scope)
    {
        Tree = tree;
        Parents = parents;
        Outer = outer;
        ParentSpecificity = parentSpecificity;
        Scope = scope;
    }

    // The context for the rules inside of a style rule.
    public SelectorContext Nest(CssSelectorList parents)
    {
        return new SelectorContext(Tree, parents, this, parents.GetParentSpecificity(ParentSpecificity), Scope);
    }

    public SelectorContext WithScope(Element scope)
    {
        return new SelectorContext(Tree, Parents, Outer?.WithScope(scope), ParentSpecificity, scope);
    }

    // In "@scope", the selector "&" stands for the root of the scope, and not for a rule around it
    // anymore.
    public SelectorContext RemoveParents()
    {
        return new SelectorContext(Tree, null, null, CssSpecificity.Zero, Scope);
    }
}
