namespace HyperText.Layout.Gradients;

// What is beyond the first and the last color of a gradient.
internal enum GradientSpread
{
    // The same color as at the end
    Pad,

    // The gradient again
    Repeat,

    // The gradient again, but every second one goes backward.
    Reflect,
}
