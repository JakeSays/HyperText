namespace HyperText.Layout.Placements;

/// <summary>
/// The form fields and their parts that have the look of the browser. If a style sheet defines the
/// look of a field, it is a usual box instead.
/// </summary>
public enum ControlKind
{
    /// <summary>
    /// A <c>button</c> element, whose content is in the lines and boxes of the box.
    /// </summary>
    Button,

    /// <summary>
    /// A button of an <c>input</c> element, such as one of the type <c>submit</c>.
    /// </summary>
    PushButton,

    /// <summary>The button of an <c>input</c> element of the type <c>color</c>.</summary>
    ColorButton,

    /// <summary>A check box.</summary>
    CheckBox,

    /// <summary>A radio button.</summary>
    RadioButton,

    /// <summary>A <c>select</c> element with several visible rows.</summary>
    ListBox,

    /// <summary>A <c>select</c> element that only displays the selected option.</summary>
    MenuList,

    /// <summary>
    /// The same if a style sheet defines the border or the background. Only the arrow has the look
    /// of the browser then.
    /// </summary>
    MenuListButton,

    /// <summary>A <c>meter</c> element.</summary>
    Meter,

    /// <summary>A <c>progress</c> element.</summary>
    ProgressBar,

    /// <summary>A field for a search text.</summary>
    SearchField,

    /// <summary>A field for a single line of text.</summary>
    TextField,

    /// <summary>A field for several lines of text.</summary>
    TextArea,

    /// <summary>The track of an <c>input</c> element of the type <c>range</c>.</summary>
    Slider,

    /// <summary>The handle on the track of such an element.</summary>
    SliderThumb,

    /// <summary>The button in a search field that removes the text.</summary>
    SearchCancelButton,

    /// <summary>The two arrows beside a number.</summary>
    SpinButton,

    /// <summary>The symbol of a calendar beside a date.</summary>
    CalendarButton,

    /// <summary>The symbol of a clock beside a time.</summary>
    ClockButton,
}
