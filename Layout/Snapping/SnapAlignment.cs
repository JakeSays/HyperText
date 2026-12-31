namespace HyperText.Layout.Snapping;

// The edge of an area that meets the same edge of the visible part. The start is always the left or
// the upper one, for every direction of the text.
internal enum SnapAlignment
{
    None,
    Start,
    Center,
    End,
}
