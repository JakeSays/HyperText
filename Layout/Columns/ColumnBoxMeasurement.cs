using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Finds out whether balanced columns are high enough for their absolute boxes. The boxes do not
// become a part of the columns.
internal sealed class ColumnBoxMeasurement : AbsoluteBoxPaginator
{
    private readonly ColumnLine _line;

    protected override FragmentainerKind Kind => FragmentainerKind.Column;

    protected override bool IsMeasuring => true;

    public ColumnBoxMeasurement(LayoutBlock content, ColumnLine line)
        : base(content.Tree, content.Style.Direction)
    {
        _line = line;
        foreach (var column in line.Columns)
        {
            AddPage(column.Fragment);
        }
    }

    protected override bool CreatePage()
    {
        if (!Tree.CountColumn())
        {
            return false;
        }

        // The new column would have the same size as the last one.
        AddPage(GetPageContent(PageCount - 1), false);
        _line.NewColumnCount++;
        return true;
    }

    protected override void AddRemainingBox(OutOfFlowBox box, BoxPlace place)
    {
    }

    protected override void Measure(LayoutResult result, LayoutUnit blockSize, LayoutUnit offset)
    {
        var shortage = ChildBreaks.FindShortage(result, Direction, blockSize, offset);
        _line.ReportShortage(shortage);

        // The box stays where it is, so nothing else shows that it does not fit.
        _line.HasBadBreak |= shortage > LayoutUnit.Zero && result.FindBlockToken() is null;
    }
}
