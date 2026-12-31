namespace HyperText.Layout.Sizing;

// A size that is not a length.
internal enum SizeKeyword
{
    Auto,
    None,

    // As large as the container
    Stretch,
    FitContent,
    MinContent,
    MaxContent,

    // The minimum size of the content, as if the aspect ratio did not exist. This is the smallest
    // size of a box with a ratio.
    MinIntrinsic,

    // The size of the content for "flex-basis"
    Content,
}
