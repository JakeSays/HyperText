namespace HyperText.Style.Animations.Timelines;

// What moves an animation forward if the scroll position decides about it instead of the time
internal enum TimelineKind
{
    // Nothing, because of the word "none" or an unknown name. The animation stays at its start.
    Missing,

    // A name of "timeline-scope" that does not belong to exactly one element. The animation does
    // not have any effect.
    Unresolved,

    // The closest scroll container around the element
    Nearest,

    // The window
    Root,

    // The element itself
    Self,

    // The way of the element through the visible part of its scroll container
    View,
}
