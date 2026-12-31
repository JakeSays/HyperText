using System.Drawing;

namespace HyperText.Layout.Placements;

// The effects of an element on the finished picture of a group
internal sealed class GroupEffects
{
    // Whether the element has any effect, or only separates its colors from those behind it.
    public bool HasEffects { get; }

    // Whether the group is necessary even if it does not have any content, for example because of
    // "backdrop-filter".
    public bool IsVisibleIfEmpty { get; }

    // Whether the colors of the group mix with those behind it.
    public bool HasBlending { get; }

    public RectangleF ReferenceBounds { get; }

    public ShapePath? ClipPath { get; }

    public GroupEffects(bool hasEffects, bool isVisibleIfEmpty, bool hasBlending, RectangleF referenceBounds, ShapePath? clipPath)
    {
        HasEffects = hasEffects;
        IsVisibleIfEmpty = isVisibleIfEmpty;
        HasBlending = hasBlending;
        ReferenceBounds = referenceBounds;
        ClipPath = clipPath;
    }
}
