namespace HyperText.Layout.Sizing;

// How to measure the content of a box.
internal enum ContentSizeKind
{
    // With the aspect ratio of the box, if it has one
    Content,

    // The content alone
    Intrinsic,
}
