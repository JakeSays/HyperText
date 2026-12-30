namespace HyperText.Parsing;

// The value of an old attribute such as width.
internal readonly struct HtmlDimension
{
    // Never negative or infinite.
    public double Value { get; }

    public HtmlDimensionUnit Unit { get; }

    public HtmlDimension(double value, HtmlDimensionUnit unit)
    {
        Value = value;
        Unit = unit;
    }
}
