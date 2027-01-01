namespace HyperText.Ui.Common.Accessibility;

// The kinds of elements that a screen reader distinguishes.
internal enum ElementRole
{
    // The whole message
    Document,
    Text,
    Heading,
    Link,
    Image,
    List,
    ListItem,
    Table,
    Row,
    Cell,
    HeaderCell,
    Quote,

    // Something with a name or a special meaning, for example the navigation or a group of fields
    Group,
    Separator,
    Button,

    // The visible part of a "details" element
    Summary,
    CheckBox,
    RadioButton,
    TextField,
    ComboBox,
    ListBox,
    Option,
    Slider,
    SpinButton,
    ProgressBar,

    // Scroll marks that display one part of the content at a time
    TabList,
    Tab,
}
