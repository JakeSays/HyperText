using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Layout.Styles;

// Finds the style that "::first-line" defines for the first line of a block, and for the elements
// in this line. See https://drafts.csswg.org/css-pseudo-4/#first-line-pseudo.
internal static class FirstLineStyles
{
    // Whether "::first-line" and "::first-letter" work for the block. The content of a text field
    // is separate from the document, a block with ruby text consists of an inline element, and the
    // parts of a formula never have these styles.
    public static bool Supports(LayoutBox? box)
    {
        return box is LayoutBlock { Kind: LayoutBoxKind.Block or LayoutBoxKind.TableCell or LayoutBoxKind.TableCaption, IsSvgText: false } and not LayoutFormula
            && box.Style.Box.Display.Inside is not CssValueKeyword.Ruby
            && box.Source is not (TextAreaElement or InputElement);
    }

    // The style of the first line, or null if the line looks like all others. The first line of a
    // block is also that of the block around it, so the rule can be for one of the outer blocks.
    public static ComputedStyle? Find(LayoutBlock block)
    {
        var current = block;
        while (current is not null && Supports(current))
        {
            var owner = current.PseudoElement;
            if (FindElement(current) is { } element && FindRule(element, owner) is { } style)
            {
                return current == block
                    ? style
                    : block.Tree.Engine.FindPartStyle(element, CssPseudoElement.FirstLine, block.Style, owner);
            }

            current = FindOuterBlock(current);
        }

        return null;
    }

    // The style of an element in the first line. The arguments are the usual style of its parent,
    // and that in the line. The result is null if the line does not have an influence on the
    // element.
    public static ComputedStyle? Find(LayoutInline inline, ComputedStyle parentStyle)
    {
        if (inline.Source is not Element element)
        {
            return null;
        }

        switch (inline.PseudoElement)
        {
            case null:
                return inline.Tree.Engine.GetCopyStyle(element, parentStyle);
            case CssPseudoElement.Before:
            case CssPseudoElement.After:
                return inline.Tree.Engine.FindPartStyle(element, inline.PseudoElement.Value, parentStyle);
            default:
                // The first letter already inherits from the line, and markers are not a part of
                // it, as in Chrome.
                return null;
        }
    }

    // The style in the first line for a node that is already in the tree
    public static ComputedStyle GetStyle(LayoutContainer container)
    {
        return FindForContainer(container) ?? container.Style;
    }

    // Whether the block is still empty, except for markers, and a style for the first letter or the
    // first line will affect its content
    public static bool HasStyledStart(LayoutBlock block)
    {
        var current = block.ColumnContent ?? block;
        if (current.Children.Exists(static child => !IsSkipped(child) && child is not LayoutInline { PseudoElement: CssPseudoElement.Marker }))
        {
            return false;
        }

        while (current is not null && Supports(current))
        {
            var owner = current.PseudoElement;
            if (FindElement(current)?.RenderingData is ElementStyle style
                && (style.FindPseudoElement(CssPseudoElement.FirstLine, owner) ?? style.FindPseudoElement(CssPseudoElement.FirstLetter, owner)) is not null)
            {
                return true;
            }

            current = FindOuterBlock(current);
        }

        return false;
    }

    // Whether the first line can still start after the child
    public static bool IsSkipped(LayoutNode child)
    {
        return child.IsFloatingOrAbsolute || child is LayoutListMarker;
    }

    private static ComputedStyle? FindForContainer(LayoutContainer container)
    {
        return container switch
        {
            LayoutBlock block => Find(block),
            LayoutInline { Parent: { } parent } inline when FindForContainer(parent) is { } parentStyle => Find(inline, parentStyle),
            _ => null,
        };
    }

    // The content of the element "details" is in a part that can have these styles as well.
    private static Element? FindElement(LayoutBlock block)
    {
        return block.PseudoElement is null or CssPseudoElement.DetailsContent
            ? block.Source as Element
            : null;
    }

    private static ComputedStyle? FindRule(Element element, CssPseudoElement? owner)
    {
        return (element.RenderingData as ElementStyle)?.FindPseudoElement(CssPseudoElement.FirstLine, owner);
    }

    // The block around this one, if both have the same first line. While the tree is under
    // construction, the block is not among the children of its parent yet.
    private static LayoutBlock? FindOuterBlock(LayoutBlock block)
    {
        if (block.IsInlineLevel || block.IsFloatingOrAbsolute || block.Parent is not LayoutBlock parent)
        {
            return null;
        }

        if (parent.ColumnContent is { } content && content != block)
        {
            parent = content;
        }

        var first = parent.Children.Find(static child => !IsSkipped(child));
        return first is null || first == block
            ? parent
            : null;
    }
}
