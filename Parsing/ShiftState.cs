namespace HyperText.Parsing;

// The position in a text that switches between characters of one byte and characters of two bytes.
internal enum ShiftState
{
    // Before the first switch.
    None,
    Error,
    OneByte,
    TwoBytes,
}
