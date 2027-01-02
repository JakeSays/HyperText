using System.Drawing;

namespace HyperText.Layout;

/// <summary>The size of a text in a <see cref="MeasuredFont" />, in CSS pixels.</summary>
public readonly struct MeasuredText
{
    /// <summary>
    /// The distance to the place where the next text would start. This includes the space at both
    /// sides of each letter.
    /// </summary>
    public double Width { get; }

    /// <summary>
    /// The rectangle around the visible parts of all letters, which can be larger or smaller than
    /// the width. The start of the text on its baseline is at zero, so the upper edge is usually
    /// negative. If nothing is visible, the rectangle is empty.
    /// </summary>
    public RectangleF InkBounds { get; }

    internal MeasuredText(double width, RectangleF inkBounds)
    {
        Width = width;
        InkBounds = inkBounds;
    }
}
