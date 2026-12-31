using System.Collections.Immutable;
using HyperText.Layout.Absolute;
using HyperText.Layout.Anchors;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Lays out the absolute boxes in columns that are on a page or in other columns. The columns can be
// on several of those.
internal sealed class NestedColumnPaginator : AbsoluteBoxPaginator
{
    private readonly AbsoluteBoxPaginator _outer;
    private readonly NestedColumns _columns;

    protected override FragmentainerKind Kind => FragmentainerKind.Column;

    public NestedColumnPaginator(AbsoluteBoxPaginator outer, NestedColumns columns)
        : base(columns.Content.Tree, columns.Content.Style.Direction)
    {
        _outer = outer;
        _columns = columns;
        foreach (var place in columns.Places)
        {
            AddPage(place.Fragment);
        }
    }

    public override PhysicalOffset GetDistance(BoxPlace parent, BoxPlace place)
    {
        return _outer.GetDistance(FindOuterPlace(parent), FindOuterPlace(place));
    }

    // A new column is always beside the last one, even if there is not enough room for it.
    protected override bool CreatePage()
    {
        if (!Tree.CountColumn())
        {
            return false;
        }

        var parent = _columns.LastParent;
        var last = _columns.Places[^1];
        var column = EmptyColumn.Create(_columns.Content, last.Fragment);
        var progression = new LogicalOffset(ColumnSizes.FindProgression(parent.Fragment), LayoutUnit.Zero);
        var size = last.Fragment.GetSize(Direction);
        var distance = Direction.ToPhysical(new LogicalRect(progression, size), default).Offset
            - Direction.ToPhysical(new LogicalRect(default, size), default).Offset;
        var place = new BoxPlace(column, last.Page, last.Offset + distance, last.RelativeOffset);
        parent.Fragment.AddPostponedBox(new FragmentLink(column, place.Offset - parent.Offset));
        _columns.Add(parent, place);
        AddPage(column);
        return true;
    }

    protected override void AddAnchorsOutside(BoxPlace content, ImmutableArray<AnchorPlace> anchors)
    {
        _outer.AddAnchors(FindOuterPlace(content), anchors);
    }

    // The box relates to the element with the columns, or to something around it.
    protected override void AddRemainingBox(OutOfFlowBox box, BoxPlace place)
    {
        _outer.AddBoxInside(box, FindOuterPlace(place));
    }

    private BoxPlace FindOuterPlace(BoxPlace place)
    {
        var column = _columns.Places[place.Page];
        return new BoxPlace(place.Fragment, column.Page, column.Offset + place.Offset, column.RelativeOffset + place.RelativeOffset);
    }
}
