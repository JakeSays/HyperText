namespace HyperText.Style.Animations.Timelines;

// Whether the scroll position is in the range of a trigger
internal enum TriggerStatus
{
    // It has not been there yet.
    Idle,
    Inside,

    // It was there before.
    Outside,
}
