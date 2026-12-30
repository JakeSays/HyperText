namespace HyperText.Css.Math;

// The numbers that a computed calculation can still depend on.
internal readonly struct CssMathInputs
{
    // The size in pixels that a percentage of 100 stands for.
    public double PercentageBase { get; }

    // The result of the first argument of "calc-size()", which the word "size" stands for.
    public double ContentSize { get; }

    // The channels of the original color, for a relative color.
    public CssColorChannels? Channels { get; }

    public CssMathInputs(double percentageBase, double contentSize = 0)
    {
        PercentageBase = percentageBase;
        ContentSize = contentSize;
    }

    public CssMathInputs(CssColorChannels channels)
    {
        // A percentage of an alpha value or a channel stays a percentage.
        const double FullPercentage = 100;
        PercentageBase = FullPercentage;
        Channels = channels;
    }
}
