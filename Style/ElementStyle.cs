using System.Collections.Immutable;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Style.Selectors;
using HyperText.Style.Values;

namespace HyperText.Style;

// What the style engine keeps on an element.
internal sealed class ElementStyle : NodeRenderingData
{
    public ComputedStyle Style { get; }

    // The style that a box inside the element relates to. It is another one than that of the
    // element for "display: contents".
    public ComputedStyle LayoutStyle { get; }

    // The style of an absolute box with its place beside an anchor, which only the layout finds
    // out, or null for the usual one
    public ComputedStyle? PositionStyle { get; set; }

    // What children get from declarations such as "top: inherit"
    public ComputedStyle InheritedStyle => PositionStyle ?? Style;

    // The style at the end of all transitions, including those of the elements around this one.
    // Usually, it is the same object. Children compare it with their earlier one to find out
    // whether they need transitions of their own.
    public ComputedStyle FinalStyle { get; private set; }

    // The styles of parts such as "::before", if a style sheet contains rules for them.
    public ImmutableArray<PseudoElementStyle> PseudoElements { get; }

    // Whether a rule is for the scroll marks of the columns, so that the layout has to count them.
    public bool HasColumnMarks { get; }

    // How the styles of the children depend on each other. This can contain too much, because
    // nothing removes an old dependency before the element gets another style.
    public SiblingDependencies ChildDependencies { get; set; }

    // The results of the layout. They disappear together with the style.
    public ElementLayoutData? LayoutData { get; set; }

    public ElementStyle(
        ComputedStyle style,
        ComputedStyle layoutStyle,
        ImmutableArray<PseudoElementStyle> pseudoElements,
        ComputedStyle? finalStyle = null,
        bool hasColumnMarks = false)
    {
        HasColumnMarks = hasColumnMarks;
        Style = style;
        FinalStyle = finalStyle ?? style;
        LayoutStyle = layoutStyle;
        PseudoElements = pseudoElements;
    }

    // Marks the layout of a node and of everything around it as outdated.
    public static void InvalidateLayout(Node? start)
    {
        for (var node = start; node is not null; node = node.ParentOrHost)
        {
            if (node.RenderingData is ElementStyle { LayoutData: { } data })
            {
                data.IsOutdated = true;
            }
        }
    }

    // The owner is the part around this one, for example in "::before::marker". It is null for a
    // part of the element itself.
    public ComputedStyle? FindPseudoElement(CssPseudoElement pseudoElement, CssPseudoElement? owner = null)
    {
        foreach (var item in PseudoElements)
        {
            if (item.PseudoElement == pseudoElement && item.Owner == owner)
            {
                return item.Style;
            }
        }

        return null;
    }

    // Only the parts of form fields and a few others need a name.
    public PseudoElementStyle? FindPart(CssPseudoElement? owner, CssPseudoElement pseudoElement, string? name = null)
    {
        foreach (var item in PseudoElements)
        {
            if (item.Owner == owner && item.PseudoElement == pseudoElement && (name is null || item.Name == name))
            {
                return item;
            }
        }

        return null;
    }

    // The style of a part of a form field, such as "-webkit-slider-thumb"
    public ComputedStyle? FindInnerElement(string name)
    {
        foreach (var item in PseudoElements)
        {
            if (item.PseudoElement is CssPseudoElement.InnerElement && item.Name == name)
            {
                return item.Style;
            }
        }

        return null;
    }

    // At its start, a transition does not change anything yet, so the other style is equal to this
    // one. Only the end is another one.
    public void CopyFinalStyles(ElementStyle other)
    {
        FinalStyle = other.FinalStyle;
        for (var i = 0; i < PseudoElements.Length; i++)
        {
            PseudoElements[i].FinalStyle = other.PseudoElements[i].FinalStyle;
        }
    }

    public StyleChange Compare(ElementStyle other)
    {
        return StyleChanges.Max(Style.Compare(other.Style), PseudoElementStyle.Compare(PseudoElements, other.PseudoElements));
    }
}
