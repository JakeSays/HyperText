using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

internal static class GridAxisExtensions
{
    extension(GridAxis axis)
    {
        public GridAxis Opposite => axis is GridAxis.Columns
            ? GridAxis.Rows
            : GridAxis.Columns;

        public LayoutUnit GetSize(LogicalSize size)
        {
            return axis is GridAxis.Columns
                ? size.Inline
                : size.Block;
        }

        public LayoutUnit GetStart(BoxStrut strut)
        {
            return axis is GridAxis.Columns
                ? strut.InlineStart
                : strut.BlockStart;
        }

        public LayoutUnit GetEnd(BoxStrut strut)
        {
            return axis is GridAxis.Columns
                ? strut.InlineEnd
                : strut.BlockEnd;
        }

        public LayoutUnit GetSum(BoxStrut strut)
        {
            return axis is GridAxis.Columns
                ? strut.InlineSum
                : strut.BlockSum;
        }
    }
}
