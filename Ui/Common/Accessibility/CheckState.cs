namespace HyperText.Ui.Common.Accessibility;

// The state of a check box, of a radio button or of an element that looks like them
internal enum CheckState
{
    Off,
    On,

    // Some of the things that belong to the check box are on, and others are off.
    Mixed,
}
