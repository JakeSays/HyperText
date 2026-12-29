using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Snapping;

// The result of a search for a place to stop
internal sealed class SnapPosition
{
    // The new scroll position in whole pixels, or null if the content can stay where it is
    public PhysicalOffset? Position { get; }

    public SnapTargets Targets { get; }

    public SnapPosition(PhysicalOffset? position, SnapTargets targets)
    {
        Position = position;
        Targets = targets;
    }
}
