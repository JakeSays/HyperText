using System.Collections.Generic;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Lays out the absolute boxes in columns that are neither on a page nor in other columns.
internal sealed class ColumnBoxPaginator : AbsoluteBoxPaginator
{
    private readonly LayoutBlock _content;
    private readonly BoxFragmentBuilder _builder;

    // The distance between the starts of two columns
    private readonly LayoutUnit _progression;
    private readonly List<PlacedColumn> _columns = [];
    private bool _hasPostponedBoxes;

    // Where the content continues after the last column so far, or null at its end
    private BlockBreakToken? _nextToken;

    protected override FragmentainerKind Kind => FragmentainerKind.Column;

    public ColumnBoxPaginator(LayoutBlock content, BoxFragmentBuilder builder, LayoutUnit progression)
        : base(content.Tree, content.Style.Direction)
    {
        _content = content;
        _builder = builder;
        _progression = progression;
    }

    public void AddColumn(BoxFragment column, LogicalOffset offset)
    {
        _columns.Add(new PlacedColumn(column, offset));
        _hasPostponedBoxes |= column.HasPostponedBoxes;
    }

    // Lays out the boxes before an element with "column-span: all", except for those whose
    // container continues after it. The result is the place where the content continues.
    public BlockBreakToken? FinishBeforeSpanner(BlockBreakToken? nextToken)
    {
        _nextToken = nextToken;
        Finish(false);
        return _nextToken;
    }

    // Lays out all boxes that are left.
    public void Finish(bool isComplete = true)
    {
        // Looking for the containers of absolute boxes is only worth its time if there are such
        // boxes.
        if (_hasPostponedBoxes)
        {
            for (var i = PageCount; i < _columns.Count; i++)
            {
                AddPage(_columns[i].Fragment);
            }

            Run(isComplete);
            Tree.ColumnNumber++;
        }
    }

    // The columns are beside each other, and not below each other like pages.
    public override PhysicalOffset GetDistance(BoxPlace parent, BoxPlace place)
    {
        return GetOffset(place.Page) + place.Offset - GetOffset(parent.Page) - parent.Offset;
    }

    protected override bool CreatePage()
    {
        if (!Tree.CountColumn())
        {
            return false;
        }

        var column = EmptyColumn.Create(_content, _columns[^1].Fragment);
        var offset = _columns[^1].Offset + new LogicalOffset(_progression, LayoutUnit.Zero);
        _nextToken = _nextToken?.MoveBehind(column.GetSize(Direction).Block);
        _builder.AddChild(column, offset);
        _columns.Add(new PlacedColumn(column, offset));
        AddPage(column);
        return true;
    }

    // The box relates to the element with the columns, or to something around it.
    protected override void AddRemainingBox(OutOfFlowBox box, BoxPlace place)
    {
        var column = _columns[place.Page];
        var rect = new PhysicalRect(place.Offset, place.Fragment.Size);
        var offset = Direction.ToLogical(rect, column.Fragment.Size).Offset + column.Offset;
        _builder.OutOfFlowCandidates.Add(box.Convert(Direction, place.Fragment.Size).Propagate(offset, default));
    }

    // The offset of a column. Only the distances between the columns count, so the size of the
    // element does not matter.
    private PhysicalOffset GetOffset(int page)
    {
        var column = _columns[page];
        return Direction.ToPhysical(new LogicalRect(column.Offset, column.Fragment.GetSize(Direction)), default).Offset;
    }
}
