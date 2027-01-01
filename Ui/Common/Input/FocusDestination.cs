namespace HyperText.Ui.Common.Input;

// Where the keyboard focus is after the control has lost it
internal enum FocusDestination
{
    // An invisible control inside this one, for a screen reader
    InnerElement,
    OtherControl,

    // The user works with another program now, and can return to the same place.
    OtherApplication,
}
