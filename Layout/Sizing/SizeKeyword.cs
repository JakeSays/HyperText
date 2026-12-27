namespace Std.Html.Layout.Sizing;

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

    // The minimum size of the content without regard to the aspect ratio. This is the smallest size of a box with a ratio.
    MinIntrinsic,

    // The size of the content for "flex-basis"
    Content,
}
