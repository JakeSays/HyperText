using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Fragments;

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

    public OutOfFlowBox(
        LayoutBox box,
        StaticPosition position,
        CssWritingDirection direction,
        LayoutInline? inlineContainer = null,
        LogicalOffset inlineContainerOffset = default)
    {
        Box = box;
        Position = position;
        Direction = direction;
        InlineContainer = inlineContainer;
        InlineContainerOffset = inlineContainerOffset;
    }

    public OutOfFlowBox Move(LogicalOffset distance)
    {
        return new OutOfFlowBox(Box, Position.Move(distance), Direction, InlineContainer, InlineContainerOffset);
    }

    public OutOfFlowBox SetInlineContainer(LayoutInline container)
    {
        return new OutOfFlowBox(Box, Position, Direction, container, InlineContainerOffset);
    }

    // Uses the coordinates of another direction.
    public OutOfFlowBox Convert(CssWritingDirection direction, PhysicalSize outerSize)
    {
        if (Direction == direction)
        {
            return this;
        }

        var offset = direction.ToLogical(Direction.ToPhysical(InlineContainerOffset, default, default), default, default);
        return new OutOfFlowBox(Box, Position.Convert(Direction, direction, outerSize), direction, InlineContainer, offset);
    }

    // Adds the offset of the content that contains the box. The relative part only counts for a box inside of the moved content.
    public OutOfFlowBox Propagate(LogicalOffset offset, LogicalOffset relativeOffset)
    {
        if (InlineContainer is not null)
        {
            return new OutOfFlowBox(Box, Position.Move(offset), Direction, InlineContainer, InlineContainerOffset + relativeOffset);
        }

        return Move(offset + relativeOffset);
    }
}
