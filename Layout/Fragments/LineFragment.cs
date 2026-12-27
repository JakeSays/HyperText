using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Fragments;

// A line of a block. When the block is finished, the lines hand over their content to its list.
internal sealed class LineFragment : Fragment
{
    private readonly List<LineChild> _children;
    private readonly ConstraintSpace _space;
    private readonly CssWritingDirection _direction;

    public LineMetrics Metrics { get; }

    // Whether nothing is in the line, so it does not need any room.
    public bool IsEmpty { get; }

    public bool HasNextLine { get; }

    // The block that fills the whole line, if there is one.
    public LayoutResult? BlockInInline { get; }

    // Whether the line only depends on its content and on the width of the block. A later layout can use it again then.
    public bool IsIndependent { get; }

    // The largest possible number of items in the list of the block, including the line itself.
    public int MaximumItemCount => _children.Count + 1;

    public LineFragment(LineFragmentBuilder builder)
        : base(builder)
    {
        _children = builder.Children;
        _space = builder.Space;
        _direction = builder.Direction;
        Metrics = builder.Metrics;
        IsEmpty = builder.IsEmpty;
        HasNextLine = builder.HasNextLine;
        BlockInInline = builder.BlockInInline;
        IsIndependent = builder.IsIndependent
            && !IsEmpty
            && BlockInInline is null
            && !DependsOnPercentageBlockSize
            && !DependsOnAvailableBlockSize
            && !HasAdjoiningDescendants
            && !MayHaveDescendantAboveStart
            && OutOfFlowBoxes.IsEmpty;
    }

    // The offset is that of the line in its block, and the size is that of the block.
    public void AddItemsTo(ImmutableArray<LineItem>.Builder items, CssWritingDirection blockDirection, LogicalOffset offset, PhysicalSize blockSize)
    {
        var physicalOffset = blockDirection.ToPhysical(offset, blockSize, Size);
        var index = items.Count;
        items.Add(default);
        AddChildren(items, 0, _children.Count, physicalOffset);
        items[index] = new LineItem(new PhysicalRect(physicalOffset, Size), this, items.Count - index - 1);
    }

    private void AddChildren(ImmutableArray<LineItem>.Builder items, int start, int end, PhysicalOffset lineOffset)
    {
        var i = start;
        while (i < end)
        {
            var child = _children[i];
            if (!child.HasContent)
            {
                i++;
                continue;
            }

            var rect = _direction.ToPhysical(new LogicalRect(child.Rect.Offset, child.GetSize(_space)), Size).Move(lineOffset);
            if (child.Result is null)
            {
                items.Add(new LineItem(rect, child));
                i++;
                continue;
            }

            var index = items.Count;
            items.Add(default);
            if (child.Count > 1)
            {
                AddChildren(items, i + 1, i + child.Count, lineOffset);
            }

            items[index] = new LineItem(rect, child, child.Result.Box, items.Count - index - 1);
            i += child.Count > 1
                ? child.Count
                : 1;
        }
    }
}
