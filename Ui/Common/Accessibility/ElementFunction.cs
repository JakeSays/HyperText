namespace HyperText.Ui.Common.Accessibility;

// What a screen reader can do with an element. In most toolkits, each of these is an interface of
// its own.
internal enum ElementFunction
{
    // Does the same as a click.
    Invoke,

    // Switches a field on or off.
    Toggle,

    // Chooses one of several elements.
    Select,

    // Opens or closes the element.
    Expand,

    // Reads or changes a number between a minimum and a maximum.
    AdjustNumber,

    // Reads or changes a text.
    ReadValue,
}
