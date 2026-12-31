namespace HyperText.Style.Values;

// How the theme draws a control such as a button.
internal enum ControlAppearance : byte
{
    // Only the style sheets define how the element looks.
    None,

    // The element "button", which can have any content.
    Button,

    // A button with only a text, such as "input type=submit".
    PushButton,

    // The button that selects a color.
    ColorButton,

    CheckBox,
    RadioButton,
    ListBox,
    MenuList,

    // A list whose border or background the document defines, so that the theme only draws the
    // arrow.
    MenuListButton,

    Meter,
    ProgressBar,
    SearchField,
    TextField,
    TextArea,
    Slider,

    // The round button of a slider
    SliderThumb,

    // The button beside the text of a search field, which removes the text.
    SearchCancelButton,

    // The two arrows beside a number
    SpinButton,

    // The symbols beside a date and a time
    CalendarButton,
    ClockButton,
}
