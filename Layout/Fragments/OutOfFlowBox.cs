using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Fragments;

// An absolute box on its way up to the ancestor that defines its position.
internal readonly struct OutOfFlowBox
{
    public LayoutBox Box { get; }

    // The place relative to the fragment that contains this object
    public StaticPosition Position { get; }

    // The direction of the coordinates of the position
    public CssWritingDirection Direction { get; }

    // The inline element that the box relates to, if this is not a block.
    public LayoutInline? InlineContainer { get; }

    // How far relative positions moved the inline element.
    public LogicalOffset InlineContainerOffset { get; }

    // Whether the first content of the box has to stay on the page where the box starts, even if
    // this content is too high.
    public bool RequiresContentBeforeBreaking { get; }

    public OutOfFlowBox(
        LayoutBox box,
        StaticPosition position,
        CssWritingDirection direction,
        LayoutInline? inlineContainer = null,
        LogicalOffset inlineContainerOffset = default,
        bool requiresContentBeforeBreaking = false)
    {
        Box = box;
        Position = position;
        Direction = direction;
        InlineContainer = inlineContainer;
        InlineContainerOffset = inlineContainerOffset;
        RequiresContentBeforeBreaking = requiresContentBeforeBreaking;
    }

    public OutOfFlowBox Move(LogicalOffset distance)
    {
        return Copy(Position.Move(distance), Direction, InlineContainer, InlineContainerOffset);
    }

    // Looks for an inline element around the box that defines its position. A box in another
    // absolute box does not pass the lines around the latter, so nothing else notices this element.
    public OutOfFlowBox FindContainer()
    {
        var node = Box.Parent;
        while (InlineContainer is null && node is not null)
        {
            var isContainer = Box.Style.IsFixed
                ? node.ContainsFixedBoxes
                : node.ContainsAbsoluteBoxes;
            if (isContainer)
            {
                return node is LayoutInline inline
                    ? Copy(Position, Direction, inline, RelativePositions.FindInlineOffset(inline, Direction))
                    : this;
            }

            node = node.Parent;
        }

        return this;
    }

    public OutOfFlowBox SetInlineContainer(LayoutInline container)
    {
        return Copy(Position, Direction, container, InlineContainerOffset);
    }

    // Uses the coordinates of another direction.
    public OutOfFlowBox Convert(CssWritingDirection direction, PhysicalSize outerSize)
    {
        if (Direction == direction)
        {
            return this;
        }

        var offset = direction.ToLogical(Direction.ToPhysical(InlineContainerOffset, default, default), default, default);
        return Copy(Position.Convert(Direction, direction, outerSize), direction, InlineContainer, offset);
    }

    // Adds the offset of the content that contains the box. The relative part only counts for a box
    // inside of the moved content.
    public OutOfFlowBox Propagate(LogicalOffset offset, LogicalOffset relativeOffset)
    {
        if (InlineContainer is not null)
        {
            return Copy(Position.Move(offset), Direction, InlineContainer, InlineContainerOffset + relativeOffset);
        }

        return Move(offset + relativeOffset);
    }

    private OutOfFlowBox Copy(
        StaticPosition position,
        CssWritingDirection direction,
        LayoutInline? inlineContainer,
        LogicalOffset inlineContainerOffset)
    {
        return new OutOfFlowBox(Box, position, direction, inlineContainer, inlineContainerOffset, RequiresContentBeforeBreaking);
    }
}
