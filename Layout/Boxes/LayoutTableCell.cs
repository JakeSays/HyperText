using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Style;

namespace Std.Html.Layout.Boxes;

internal sealed class LayoutTableCell : LayoutBlock
{
    private const int MaximumRowSpan = 65534;

    private readonly TableCellElement? _element;

    public int ColumnSpan => _element?.ColumnSpan ?? 1;

    // The number can go beyond the last row of the section. In the document, zero stands for all rows until there.
    public int RowSpan => _element?.RowSpan switch
    {
        null => 1,
        0 => MaximumRowSpan,
        { } span => span,
    };

    public LayoutTableCell(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.TableCell, pseudoElement)
    {
        _element = pseudoElement is null
            ? source as TableCellElement
            : null;
    }

    // The result depends on the borders, which can belong to the table.
    protected override bool CanCacheSizes()
    {
        return base.CanCacheSizes() && Parent?.FindContainingBox()?.Parent is not LayoutTable { HasCollapsedBorders: true };
    }
}
