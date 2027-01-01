namespace HyperText.Ui.Common.Input;

// Why the control has the keyboard focus now
internal enum FocusReason
{
    // The user has clicked the control, or the program has moved the focus.
    Other,

    // The user has pressed the Tab key in the control before this one.
    TabForward,

    // The user has pressed Shift+Tab in the control after this one.
    TabBackward,

    // An invisible control has the focus in place of an element, for a screen reader.
    InnerElement,
}
