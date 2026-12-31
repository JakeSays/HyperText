using System;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.MathMl;
using HyperText.Style;

namespace HyperText.Layout.Boxes;

internal sealed class LayoutTableCell : LayoutBlock
{
    private const int MaximumColumnSpan = 1000;
    private const int MaximumRowSpan = 65534;

    public int ColumnSpan { get; } = 1;

    // The number can go beyond the last row of the section. In the document, zero stands for all
    // rows until there.
    public int RowSpan { get; } = 1;

    // Whether this is a cell of a table in a formula. Its content is in an anonymous row.
    public bool IsInFormula { get; }

    // Whether the borders are between the cells, so that each cell only has a half of them.
    public bool HasSharedBorders
    {
        get
        {
            var parent = Parent;
            while (parent is not null and not LayoutTable)
            {
                parent = parent.Parent;
            }

            return parent is LayoutTable { HasCollapsedBorders: true };
        }
    }

    public LayoutTableCell(LayoutTree tree, Node? source, ComputedStyle style, CssPseudoElement? pseudoElement = null)
        : base(tree, source, style, LayoutBoxKind.TableCell, pseudoElement)
    {
        if (pseudoElement is not null)
        {
            return;
        }

        if (source is TableCellElement cell)
        {
            ColumnSpan = cell.ColumnSpan;
            RowSpan = GetRowCount(cell.RowSpan);
        }
        else if (source is MathMlElement { Name.LocalName: "mtd" } element)
        {
            IsInFormula = true;
            ColumnSpan = ReadSpan(element, "columnspan", 1, MaximumColumnSpan);
            RowSpan = GetRowCount(ReadSpan(element, "rowspan", 0, MaximumRowSpan));
        }
    }

    public override void Add(LayoutNode child)
    {
        if (!IsInFormula)
        {
            base.Add(child);
            return;
        }

        if (LastChild is not LayoutFormula row)
        {
            row = LayoutFormula.CreateRow(this, true);
            base.Add(row);
        }

        child.Parent = row;
        row.Add(child);
    }

    // The result depends on the borders, which can belong to the table.
    protected override bool CanCacheSizes()
    {
        return base.CanCacheSizes() && !HasSharedBorders;
    }

    private static int GetRowCount(int span)
    {
        return span == 0
            ? MaximumRowSpan
            : span;
    }

    private static int ReadSpan(Element element, string attribute, int minimum, int maximum)
    {
        return NumberRules.ParseNonNegativeInteger(element.GetAttribute(attribute)) is { } span
            ? (int)Math.Clamp(span, minimum, maximum)
            : 1;
    }
}
