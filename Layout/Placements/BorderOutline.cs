namespace HyperText.Layout.Placements;

/// <summary>
/// The form of a border that is not a rectangle with round corners, because of the property
/// <c>corner-shape</c> or <c>border-shape</c>.
/// </summary>
public sealed class BorderOutline
{
    /// <summary>
    /// The outer edge of the border. If <see cref="LineWidth" /> is not zero, it is the middle of
    /// the border.
    /// </summary>
    public ShapePath Outer { get; }

    /// <summary>
    /// The inner edge of the border. If <see cref="LineWidth" /> is not zero, it is the same as
    /// <see cref="Outer" />.
    /// </summary>
    public ShapePath Inner { get; }

    /// <summary>
    /// The edge of the background if <c>background-clip</c> has its usual value. The background is
    /// only visible where this area and <see cref="BoxPlacement.BorderBounds" /> overlap, because a
    /// border with <c>border-shape</c> can be larger than the box.
    /// </summary>
    public ShapePath Background { get; }

    /// <summary>
    /// The width of the border in CSS pixels if it is a line along <see cref="Outer" />. This is
    /// only possible with <c>border-shape</c>. If the width is zero, the border is the area between
    /// the two edges.
    /// </summary>
    public float LineWidth { get; }

    /// <summary>
    /// The side whose color applies to the whole border. A border with <c>border-shape</c> only has
    /// one color, also if the widths of all sides are zero. The value is
    /// <see cref="PlacementSides.None" /> for <c>corner-shape</c>, where each side has its own
    /// look.
    /// </summary>
    public PlacementSides ColorSide { get; }

    internal BorderOutline(ShapePath outer, ShapePath inner, ShapePath background, float lineWidth, PlacementSides colorSide)
    {
        Outer = outer;
        Inner = inner;
        Background = background;
        LineWidth = lineWidth;
        ColorSide = colorSide;
    }
}
