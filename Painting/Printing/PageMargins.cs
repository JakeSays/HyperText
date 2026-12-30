namespace HyperText.Painting.Printing;

/// <summary>The margins of a printed page in units of 1/96 inch.</summary>
public sealed class PageMargins
{
    /// <summary>The margin at the top.</summary>
    public double Top { get; }

    /// <summary>The margin on the right.</summary>
    public double Right { get; }

    /// <summary>The margin at the bottom.</summary>
    public double Bottom { get; }

    /// <summary>The margin on the left.</summary>
    public double Left { get; }

    /// <summary>Creates four different margins in the order of CSS.</summary>
    /// <param name="top">The margin at the top.</param>
    /// <param name="right">The margin on the right.</param>
    /// <param name="bottom">The margin at the bottom.</param>
    /// <param name="left">The margin on the left.</param>
    public PageMargins(double top, double right, double bottom, double left)
    {
        Top = top;
        Right = right;
        Bottom = bottom;
        Left = left;
    }

    /// <summary>Creates four equal margins.</summary>
    /// <param name="margin">The width of each margin.</param>
    public PageMargins(double margin)
        : this(margin, margin, margin, margin)
    {
    }
}
