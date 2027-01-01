namespace HyperText.Ui.Common.Accessibility;

// What a screen reader does with an option of a list
internal enum OptionAction
{
    // Only this option is on afterward.
    Choose,

    // The other options stay as they are.
    Add,
    Remove,
}
