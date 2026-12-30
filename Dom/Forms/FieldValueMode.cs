namespace HyperText.Dom.Forms;

// What the property "Value" of an input field means. The HTML Standard has the same modes.
internal enum FieldValueMode
{
    // The current value, which the "value" attribute only initializes.
    Value,

    // The "value" attribute itself.
    Attribute,

    // The "value" attribute itself, or "on" if it is missing.
    AttributeOrOn,

    // The name of the chosen file.
    FileName,
}
