using HyperText.Css.Values;

namespace HyperText.Css.Rules;

// A descriptor with its value, such as "font-display: swap".
internal readonly struct CssDescriptorValue
{
    public CssDescriptor Descriptor { get; }

    public CssValue Value { get; }

    // The name of a local variable in "@function".
    public string? CustomName { get; }

    public CssDescriptorValue(CssDescriptor descriptor, CssValue value, string? customName = null)
    {
        Descriptor = descriptor;
        Value = value;
        CustomName = customName;
    }
}
