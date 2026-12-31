using HyperText.Css.Properties;

namespace HyperText.Style.Anchors;

// Finds the places of anchors for the style of a box. Only the layout knows them, so it provides
// this object while it looks for the place of the box.
internal abstract class AnchorSource
{
    // The direction of the container that the place of the box relates to
    public abstract CssWritingDirection ContainerDirection { get; }

    // The result is in pixels of the screen, or null if the anchor does not exist or if the side
    // does not belong to the direction of the property. The builder already contains the properties
    // that define the default anchor and the area.
    public abstract float? FindLength(AnchorQuery query, StyleBuilder builder);
}
