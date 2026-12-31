using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The decisions of a table about one of its cells.
internal sealed class TableCellConstraints
{
    // The borders of the cell. If borders are shared between cells, these are halves of the shared
    // ones.
    public BoxStrut Borders { get; }

    public int ColumnIndex { get; }

    // The common baseline of the row, or null while the row is being measured.
    public LayoutUnit? AlignmentBaseline { get; }

    public bool HasCollapsedBorders { get; }

    // Whether the cell does not draw its borders and background if it is empty.
    public bool HidesIfEmpty { get; }

    // Whether the height of the table is limited. Then, scroll containers in the cell start with
    // their smallest height.
    public bool IsRestrictedBlockSize { get; }

    // Whether all columns of the cell are hidden.
    public bool IsHidden { get; }

    public TableCellConstraints(
        BoxStrut borders,
        int columnIndex,
        LayoutUnit? alignmentBaseline,
        bool hasCollapsedBorders,
        bool hidesIfEmpty,
        bool isRestrictedBlockSize,
        bool isHidden)
    {
        IsHidden = isHidden;
        Borders = borders;
        ColumnIndex = columnIndex;
        AlignmentBaseline = alignmentBaseline;
        HasCollapsedBorders = hasCollapsedBorders;
        HidesIfEmpty = hidesIfEmpty;
        IsRestrictedBlockSize = isRestrictedBlockSize;
    }

    // The baseline does not count, because a different one can still lead to the same result.
    public bool HasSameContext(TableCellConstraints other)
    {
        return Borders == other.Borders
            && ColumnIndex == other.ColumnIndex
            && HasCollapsedBorders == other.HasCollapsedBorders
            && HidesIfEmpty == other.HidesIfEmpty
            && IsRestrictedBlockSize == other.IsRestrictedBlockSize
            && IsHidden == other.IsHidden;
    }
}
