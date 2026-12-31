using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// A scroll bar of a box with the look of the browser. The bounds are the whole bar. If a style
/// sheet defines another look with <c>::-webkit-scrollbar</c>, each part is a
/// <see cref="BoxPlacement" /> instead.
/// </summary>
public sealed class ScrollBarPlacement : Placement
{
    /// <summary>Whether the bar scrolls the content to the left and to the right.</summary>
    public bool IsHorizontal { get; }

    /// <summary>Whether the bar is on top of the content instead of beside it.</summary>
    public bool IsOverlay { get; }

    /// <summary>The area in which the thumb moves.</summary>
    public RectangleF Track { get; }

    /// <summary>
    /// The part that shows the visible area. It is empty if the content fits into the box.
    /// </summary>
    public RectangleF Thumb { get; }

    /// <summary>
    /// The button at the start of the bar. It is empty if the bar does not have buttons.
    /// </summary>
    public RectangleF StartButton { get; }

    /// <summary>
    /// The button at the end of the bar. It is empty if the bar does not have buttons.
    /// </summary>
    public RectangleF EndButton { get; }

    internal ScrollBarPlacement(
        PlacementOwner owner,
        RectangleF bounds,
        PlacementMatrix? transform,
        bool isHorizontal,
        bool isOverlay,
        RectangleF track,
        RectangleF thumb,
        RectangleF startButton,
        RectangleF endButton)
        : base(owner, bounds, transform)
    {
        IsHorizontal = isHorizontal;
        IsOverlay = isOverlay;
        Track = track;
        Thumb = thumb;
        StartButton = startButton;
        EndButton = endButton;
    }
}
