using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// A straight line: a rule between columns or rows, a border that two cells of a table share, or a
/// line in a formula. The bounds are the area of the line, and they are on whole pixels of the
/// screen.
/// </summary>
public sealed class RulePlacement : Placement
{
    /// <summary>
    /// The look of the line as a value of <c>border-style</c>, for example <c>solid</c> or
    /// <c>dashed</c>. Values such as <c>ridge</c> consist of two colors.
    /// </summary>
    public string LineStyle { get; }

    /// <summary>The color as a text of CSS, for example <c>rgb(255, 0, 0)</c>.</summary>
    public string Color { get; }

    /// <summary>
    /// The side of a box on which a border would look like this line. The colors depend on the side
    /// for each of the values <c>inset</c>, <c>outset</c>, <c>groove</c> and <c>ridge</c>. The line
    /// is vertical if this is the left or the right side.
    /// </summary>
    public PlacementSides Side { get; }

    /// <summary>Whether the direction of the line is from top to bottom.</summary>
    public bool IsVertical => Side is PlacementSides.Left or PlacementSides.Right;

    internal RulePlacement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform, string lineStyle, string color, PlacementSides side)
        : base(owner, bounds, transform)
    {
        LineStyle = lineStyle;
        Color = color;
        Side = side;
    }
}
