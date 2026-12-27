using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;

namespace Std.Html.Layout.Fragments;

// Lines from an earlier layout that are still right. They only move together.
internal sealed class LineGroupFragment : Fragment
{
    private readonly LineGroup _group;

    public int ItemCount => _group.Items.Length;

    public LineGroupFragment(FragmentBuilder builder, LineGroup group)
        : base(builder)
    {
        _group = group;
    }

    public void AddItemsTo(ImmutableArray<LineItem>.Builder items, LogicalOffset offset)
    {
        var distance = new PhysicalOffset(
            Style.Text.Direction is CssValueKeyword.Rtl
                ? -offset.Inline
                : offset.Inline,
            offset.Block - _group.OldBlockOffset);
        var block = (LayoutBlock)Node;
        foreach (var item in _group.Items)
        {
            items.Add(new LineItem(item, distance, _group.TextDistance, block));
        }
    }
}
