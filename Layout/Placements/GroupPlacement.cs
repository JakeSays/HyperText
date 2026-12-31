using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;

namespace HyperText.Layout.Placements;

/// <summary>
/// Something that applies to several items of <see cref="PageLayout.DrawingOrder" /> together:
/// clips, a transformation, or effects such as <c>opacity</c>. The bounds are the area of the items
/// in the group, in the coordinates around the group.
/// </summary>
public sealed class GroupPlacement : Placement
{
    /// <summary>
    /// The areas that limit what is visible of the group. All of them apply at the same time. They
    /// have the coordinates around the group.
    /// </summary>
    public ImmutableArray<ClipShape> Clips { get; }

    /// <summary>
    /// The matrix from the coordinates of the items in the group to those around it, or null if
    /// both are the same. An application adds it to its own transformation while it draws the
    /// items.
    /// </summary>
    public Matrix4x4? ContentTransform { get; }

    /// <summary>
    /// Whether effects of <see cref="Placement.Element" /> apply to the finished picture of the
    /// group: <c>opacity</c>, <c>filter</c>, <c>backdrop-filter</c>, <c>mask</c>, <c>clip-path</c>
    /// and <c>mix-blend-mode</c>. The application reads them with
    /// <see cref="LayoutEngine.GetValue(Placement, string)" />. In browsers, <c>backdrop-filter</c>
    /// does not have an effect on the shapes and texts of SVG images.
    /// </summary>
    public bool HasEffects { get; }

    /// <summary>
    /// Whether colors in the group only mix with other colors in it if an item has a
    /// <c>mix-blend-mode</c>, and not with what is behind the group.
    /// </summary>
    public bool IsIsolated { get; }

    /// <summary>
    /// The box of the element, which <c>mask</c> and <c>filter</c> relate to. It is empty if the
    /// group does not have effects.
    /// </summary>
    public RectangleF ReferenceBounds { get; }

    /// <summary>
    /// The visible area if <c>clip-path</c> contains a function such as <c>circle()</c> or the name
    /// of a box, or null for everything else. For the URI of a <c>clipPath</c> element,
    /// <see cref="PageLayout.FindContent" /> returns its shapes.
    /// </summary>
    public ShapePath? ClipPath { get; }

    internal GroupPlacement(
        PlacementOwner owner,
        RectangleF bounds,
        PlacementMatrix? transform,
        ImmutableArray<ClipShape> clips,
        Matrix4x4? contentTransform,
        GroupEffects? effects)
        : base(owner, bounds, transform)
    {
        Clips = clips;
        ContentTransform = contentTransform;
        HasEffects = effects is { HasEffects: true };
        IsIsolated = effects is not null;
        ReferenceBounds = effects?.ReferenceBounds ?? default;
        ClipPath = effects?.ClipPath;
    }
}
