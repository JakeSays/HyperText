using System.Drawing;
using System.Numerics;
using HyperText.Dom;
using HyperText.Style;

namespace HyperText.Layout.Placements;

/// <summary>
/// Something on a page with its place, for example a box or a text. All lengths are in CSS pixels,
/// and contain the position of the rectangle for the layout.
/// </summary>
/// <remarks>
/// The object never changes. It stays valid after later changes of the document, and after the end
/// of the <see cref="LayoutEngine" />.
/// </remarks>
public abstract class Placement
{
    // Shared by everything in the same box
    private readonly PlacementMatrix? _transform;

    /// <summary>
    /// The element whose style applies. It is null for a box that only exists for the layout, for
    /// example around a text beside a block.
    /// </summary>
    public Element? Element { get; }

    /// <summary>
    /// The name of a part of the element, such as <c>::before</c> or <c>::marker</c>, or null for
    /// the element itself.
    /// </summary>
    public string? Part { get; }

    /// <summary>The smallest rectangle around the object, before any transformation.</summary>
    public RectangleF Bounds { get; }

    /// <summary>
    /// The matrix that moves a point of <see cref="Bounds" /> to its place on the page, or null if
    /// nothing around the object is transformed.
    /// </summary>
    /// <remarks>
    /// The matrix already contains the transformations of all boxes around the object, and the
    /// values of <c>transform-origin</c>, <c>perspective</c> and <c>offset-path</c>. An application
    /// that draws the items in <see cref="PageLayout.DrawingOrder" /> does not need it, because the
    /// groups contain the same transformations.
    /// </remarks>
    public Matrix4x4? Transform => _transform?.Value;

    // The style at the time of the layout, or null if the object lacks one
    internal ComputedStyle? Style { get; }

    internal PlacementMatrix? Matrix => _transform;

    internal Placement(PlacementOwner owner, RectangleF bounds, PlacementMatrix? transform)
    {
        Element = owner.Element;
        Part = owner.Part;
        Style = owner.Style;
        Bounds = bounds;
        _transform = transform;
    }
}
