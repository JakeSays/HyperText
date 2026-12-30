namespace HyperText.Layout.Sizing;

// What "fit-content" means if the available space is not known.
internal enum FitContentMode
{
    // The smaller size for a minimum, and the larger one for a maximum
    Normal,

    // The smaller size, to find the minimum of the container
    MinimumContribution,

    // The larger size, to find the maximum of the container
    MaximumContribution,
}
