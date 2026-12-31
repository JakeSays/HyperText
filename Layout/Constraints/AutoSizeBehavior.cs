namespace HyperText.Layout.Constraints;

// What the size "auto" means for a box. The container decides on that.
internal enum AutoSizeBehavior : byte
{
    // As large as the content, within the available space.
    FitContent,

    // As large as the available space. If the box has an aspect ratio and the other size is known,
    // the ratio wins.
    StretchImplicit,

    // As large as the available space in any case.
    StretchExplicit,
}
