using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Fragments;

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
        var left = Style.Text.Direction is CssValueKeyword.Rtl
            ? -offset.Inline
            : offset.Inline;
        var distance = new PhysicalOffset(left, offset.Block - _group.OldBlockOffset);
        var block = (LayoutBlock)Node;
        foreach (var item in _group.Items)
        {
            items.Add(new LineItem(item, distance, _group.TextDistance, block));
        }
    }
}
