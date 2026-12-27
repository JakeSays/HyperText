using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Sizing;

// The size of a box as far as it is known before the layout of its content.
internal readonly struct BoxGeometry
{
    // The size including borders and paddings. The height is often not known yet.
    public LogicalSize BorderBoxSize { get; }

    public BoxStrut Border { get; }

    public BoxStrut Padding { get; }

    public BoxStrut BorderPadding => Border + Padding;

    public BoxGeometry(LogicalSize borderBoxSize, BoxStrut border, BoxStrut padding)
    {
        BorderBoxSize = borderBoxSize;
        Border = border;
        Padding = padding;
    }
}
