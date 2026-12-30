namespace HyperText.Painting.Forms;

// What the user does with a form field, which decides about its colors
internal enum ControlState
{
    Normal,

    // The field does not react.
    Disabled,

    // The mouse points at the field.
    Hovered,
    Pressed,
}
