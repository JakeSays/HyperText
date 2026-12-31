using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Constraints;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// An element such as "span", which is a part of one or more lines.
internal sealed class LayoutInline : LayoutContainer
{
    public override bool IsInlineLevel => true;

    // Inline elements ignore transforms.
    public override bool ContainsFixedBoxes => Style.HasFilter;

    public override bool ContainsAbsoluteBoxes => Style.IsPositioned || ContainsFixedBoxes;

    // Whether the element contains text with annotations above or below it, like the element
    // "ruby".
    public bool IsRuby => Style.Box.Display is { IsInline: true, Inside: CssValueKeyword.Ruby };

    // Whether the element is such an annotation, like the element "rt".
    public bool IsRubyAnnotation => Style.Box.Display.Outside is CssValueKeyword.RubyText;

    // Whether the element needs a fragment of its own in each line. If it does not have borders and
    // the like, its content is enough.
    public bool NeedsFragment => NeedsFragmentFor(Style);

    // A PDF file needs the areas of links.
    private bool IsPrintedLink => Tree.IsPrint && Source is AnchorElement && PseudoElement is null;

    // Whether this is generated content in a ruby annotation. In Chrome, such content always has a
    // fragment, and the padding of the annotation then does not count.
    private bool IsAnnotationPart
    {
        get
        {
            if (PseudoElement is not (CssPseudoElement.Before or CssPseudoElement.After))
            {
                return false;
            }

            var element = Parent as LayoutInline;
            while (element is { IsRubyAnnotation: false })
            {
                element = element.Parent as LayoutInline;
            }

            return element is not null;
        }
    }

    public LayoutInline(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, pseudoElement)
    {
    }

    // The same with the style of the first line, which can differ
    public bool NeedsFragmentFor(ComputedStyle style)
    {
        return style.HasBoxDecoration
            || style.HasMarginOrPadding
            || style.HasGroupEffect
            || style.TextBoxTrims is not TextBoxTrims.None
            || ContainsAbsoluteBoxes
            || IsPrintedLink
            || IsAnchor
            || IsAnnotationPart;
    }

    // A block inside of an inline element gets an anonymous block, which is a line of its own.
    public override void Add(LayoutNode child)
    {
        var isTablePart = child is LayoutBox
        {
            Kind: LayoutBoxKind.TableCaption
                or LayoutBoxKind.TableColumnGroup
                or LayoutBoxKind.TableColumn
                or LayoutBoxKind.TableSection
                or LayoutBoxKind.TableRow
                or LayoutBoxKind.TableCell,
        };
        if (child.IsInlineLevel || child.IsFloatingOrAbsolute || isTablePart)
        {
            base.Add(child);
            return;
        }

        if (LastChild is not LayoutBlock { IsBlockInInline: true } wrapper)
        {
            // The direction is that of the block around the element, because the wrapper stands for
            // a part of it.
            var direction = FindContainingBox()?.Style.Text.Direction ?? Style.Text.Direction;
            wrapper = new LayoutBlock(Tree, null, Tree.CreateAnonymousStyle(Style, StyleDisplay.Block, direction), LayoutBoxKind.Block, null, true);
            Append(wrapper);
        }

        wrapper.Add(child);
    }
}
