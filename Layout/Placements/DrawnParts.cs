using System;

namespace HyperText.Layout.Placements;

/// <summary>
/// The parts of a box or shape that an item of <see cref="PageLayout.DrawingOrder" /> consists of.
/// Their order is that of the values, from the lowest to the highest.
/// </summary>
[Flags]
public enum DrawnParts
{
    /// <summary>None of the parts.</summary>
    None = 0,

    /// <summary>The shadows of <c>box-shadow</c> outside of the box.</summary>
    OuterShadow = 1,

    /// <summary>The background with its color and its images.</summary>
    Background = 2,

    /// <summary>The shadows of <c>box-shadow</c> with the word <c>inset</c>.</summary>
    InnerShadow = 4,

    /// <summary>The border, or its image.</summary>
    Border = 8,

    /// <summary>The inside of a shape, with the value of <c>fill</c>.</summary>
    Fill = 16,

    /// <summary>
    /// The line around a shape, with the value of <c>stroke</c>. It is below the inside if
    /// <c>paint-order</c> of the element has this order.
    /// </summary>
    Stroke = 32,
}
