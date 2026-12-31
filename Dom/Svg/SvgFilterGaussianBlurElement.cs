namespace HyperText.Dom.Svg;

public sealed partial class SvgFilterGaussianBlurElement
{
    /// <summary>
    /// Changes the <c>stdDeviation</c> attribute, which decides how strong the effect is.
    /// </summary>
    /// <param name="deviationX">The horizontal distance.</param>
    /// <param name="deviationY">The vertical distance.</param>
    public void SetStandardDeviation(double deviationX, double deviationY)
    {
        SetNumbers("stdDeviation", deviationX, deviationY);
    }
}
