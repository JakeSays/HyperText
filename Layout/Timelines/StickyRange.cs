namespace HyperText.Layout.Timelines;

// The part of a "view()" timeline during which a sticky box stays at an edge of the visible area
internal enum StickyRange
{
    BeforeEntry,
    DuringEntry,
    WhileContained,
    WhileCovering,
    DuringExit,
    AfterExit,
}
