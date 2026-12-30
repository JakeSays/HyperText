using HyperText.Layout.Geometry;

namespace HyperText.Layout.Sizing;

// The size of a box as far as it is known before the layout of its content.
internal readonly struct BoxGeometry
{
    // The size including borders and paddings. The height is often not known yet.
    public LogicalSize BorderBoxSize { get; }

    public BoxStrut Border { get; }

    public BoxStrut Padding { get; }

    // The room for scroll bars between the border and the padding. A size in the style includes it.
    public BoxStrut ScrollbarRoom { get; }

    public BoxStrut BorderPadding => Border + Padding;

    // Everything around the content
    public BoxStrut Edges => Border + Padding + ScrollbarRoom;

    public BoxGeometry(LogicalSize borderBoxSize, BoxStrut border, BoxStrut padding, BoxStrut scrollbarRoom = default)
    {
        BorderBoxSize = borderBoxSize;
        Border = border;
        Padding = padding;
        ScrollbarRoom = scrollbarRoom;
    }
}
