using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Ruby;
using HyperText.Layout.Text;

namespace HyperText.Layout.Fragments;

// A line of a block. When the block is finished, the lines hand over their content to its list.
internal sealed class LineFragment : Fragment
{
    private readonly List<LineChild> _children;
    private readonly List<PlacedRubyColumn> _annotations;
    private readonly ConstraintSpace _space;
    private readonly CssWritingDirection _direction;

    public LineMetrics Metrics { get; }

    // Whether nothing is in the line, so it does not need any room.
    public bool IsEmpty { get; }

    // Whether spaces at the end of the text are outside of the line.
    public bool HasHangingSpaces { get; }

    // Where the next line starts, or null if this is the last one.
    public LineContinuation? Next { get; }

    // Whether the line only contains a box that continues from the page before. The text goes on in
    // another line.
    public bool IsInParallelFlow { get; }

    // The block that fills the whole line, if there is one.
    public LayoutResult? BlockInInline { get; }

    // Whether the line only depends on its content and on the width of the block. A later layout
    // can use it again then.
    public bool IsIndependent { get; }

    // The largest possible number of items in the list of the block, including the line itself.
    public int MaximumItemCount
    {
        get
        {
            var count = _children.Count + 1;
            foreach (var annotation in _annotations)
            {
                count += annotation.Children.Count + 1;
            }

            return count;
        }
    }

    public LineFragment(LineFragmentBuilder builder)
        : base(builder)
    {
        _children = builder.Children;
        _annotations = builder.Annotations ?? [];
        _space = builder.Space;
        _direction = builder.Direction;
        Metrics = builder.Metrics;
        IsEmpty = builder.IsEmpty;
        HasHangingSpaces = builder.HasHangingSpaces;
        Next = builder.Next;
        IsInParallelFlow = builder.IsInParallelFlow;
        BlockInInline = builder.BlockInInline;
        IsIndependent = builder.IsIndependent
            && !IsEmpty
            && BlockInInline is null
            && !DependsOnPercentageBlockSize
            && !DependsOnAvailableBlockSize
            && !HasAdjoiningDescendants
            && !MayHaveDescendantAboveStart
            && OutOfFlowBoxes.IsEmpty
            && Anchors.IsEmpty;
    }

    // The offset is that of the line in its block, and the size is that of the block.
    public void AddItemsTo(ImmutableArray<LineItem>.Builder items, CssWritingDirection blockDirection, LogicalOffset offset, PhysicalSize blockSize)
    {
        var physicalOffset = blockDirection.ToPhysical(offset, blockSize, Size);
        var index = items.Count;
        items.Add(default);
        AddChildren(items, _children, 0, _children.Count, physicalOffset);
        foreach (var annotation in _annotations)
        {
            AddAnnotation(items, annotation, physicalOffset);
        }

        items[index] = new LineItem(LineItemKind.Line, new PhysicalRect(physicalOffset, Size), this, items.Count - index - 1);
    }

    private void AddAnnotation(ImmutableArray<LineItem>.Builder items, PlacedRubyColumn annotation, PhysicalOffset lineOffset)
    {
        var children = annotation.Children;
        var first = children.Find(static child => child.HasInflowContent);
        if (first is null)
        {
            // Only floating boxes are left.
            AddChildren(items, children, 0, children.Count, lineOffset);
            return;
        }

        var last = children.FindLast(static child => child.HasInflowContent)!;
        var width = last.Rect.Offset.Inline + last.GetSize(_space).Inline - first.Rect.Offset.Inline;
        var rect = new LogicalRect(first.Rect.Offset, new LogicalSize(width, annotation.Line!.Metrics.Height));
        var index = items.Count;
        items.Add(default);
        AddChildren(items, children, 0, children.Count, lineOffset);
        items[index] = new LineItem(LineItemKind.Annotation, _direction.ToPhysical(rect, Size).Move(lineOffset), this, items.Count - index - 1);
    }

    private void AddChildren(ImmutableArray<LineItem>.Builder items, List<LineChild> children, int start, int end, PhysicalOffset lineOffset)
    {
        var i = start;
        while (i < end)
        {
            var child = children[i];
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
                AddChildren(items, children, i + 1, i + child.Count, lineOffset);
            }

            items[index] = new LineItem(rect, child, child.Result.Box, items.Count - index - 1);
            i += child.Count > 1
                ? child.Count
                : 1;
        }
    }
}
