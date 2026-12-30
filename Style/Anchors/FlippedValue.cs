using System;
using System.Text;
using HyperText.Css;
using HyperText.Css.Values;

namespace HyperText.Style.Anchors;

// Stands for the value of another property in the first position of a box. The cascade replaces it.
internal sealed class FlippedValue : CssValue
{
    public CssPropertyId Source { get; }

    public FlippedValue(CssPropertyId source)
    {
        Source = source;
    }

    public override CssValue Compute(CssValueContext context)
    {
        throw new InvalidOperationException("Only the cascade can find the value of another property.");
    }

    public override void AppendTo(StringBuilder output)
    {
        output.Append(CssProperties.GetName(Source));
    }
}
