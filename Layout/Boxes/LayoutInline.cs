using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// An element such as "span", which is a part of one or more lines.
internal sealed class LayoutInline : LayoutContainer
{
    public override bool IsInlineLevel => true;

    // Whether absolute boxes inside relate to this element.
    public bool ContainsAbsoluteBoxes => Style.IsPositioned;

    // Whether the element needs a fragment of its own in each line. Without borders and the like, its content is enough.
    public bool NeedsFragment => Style.HasBoxDecoration || Style.HasMarginOrPadding || Style.HasGroupEffect || ContainsAbsoluteBoxes;

    public LayoutInline(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, pseudoElement)
    {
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
            // The direction is that of the block around the element, because the wrapper stands for a part of it.
            var direction = FindContainingBox()?.Style.Text.Direction ?? Style.Text.Direction;
            wrapper = new LayoutBlock(Tree, null, Tree.CreateAnonymousStyle(Style, StyleDisplay.Block, direction), LayoutBoxKind.Block, null, true);
            Append(wrapper);
        }

        wrapper.Add(child);
    }
}
