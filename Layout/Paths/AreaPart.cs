namespace HyperText.Layout.Paths;

// A part of an area with a horizontal line at the top and at the bottom, and a straight line on
// each side
internal readonly struct AreaPart
{
    public double Top { get; }

    public double Bottom { get; }

    // The left side at the top and at the bottom
    public double UpperLeft { get; }

    public double LowerLeft { get; }

    public double UpperRight { get; }

    public double LowerRight { get; }

    public AreaPart(double top, double bottom, double upperLeft, double lowerLeft, double upperRight, double lowerRight)
    {
        Top = top;
        Bottom = bottom;
        UpperLeft = upperLeft;
        LowerLeft = lowerLeft;
        UpperRight = upperRight;
        LowerRight = lowerRight;
    }
}
