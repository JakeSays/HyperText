namespace HyperText.Dom.Svg;

public sealed partial class SvgFilterDropShadowElement
{
    /// <summary>
    /// Changes the <c>stdDeviation</c> attribute, which decides how soft the edges of the shadow
    /// are.
    /// </summary>
    /// <param name="deviationX">The horizontal distance.</param>
    /// <param name="deviationY">The vertical distance.</param>
    public void SetStandardDeviation(double deviationX, double deviationY)
    {
        SetNumbers("stdDeviation", deviationX, deviationY);
    }
}
