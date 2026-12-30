namespace HyperText.Style.Anchors;

// Which of three neighboring parts belong to an area: before the anchor, beside it, and after it.
internal enum AreaSpan : byte
{
    All,
    Start,
    StartToCenter,
    Center,
    CenterToEnd,
    End,
}
