namespace HyperText.Dom.Forms;

// The messages about wrong values in form fields. An application in another language replaces them.
internal sealed class ValidationTexts
{
    public static readonly ValidationTexts English = new();

    public string MissingValue { get; set; } = "Fill out this field.";

    public string MissingOption { get; set; } = "Choose an item from the list.";

    public string UncheckedBox { get; set; } = "Check this box to continue.";

    public string MissingChoice { get; set; } = "Choose one of these options.";

    public string MissingFile { get; set; } = "Choose a file.";

    public string WrongWebAddress { get; set; } = "Enter a web address.";

    public string WrongMailAddress { get; set; } = "Enter an email address.";

    public string WrongFormat { get; set; } = "Use the format that this field requires.";

    // The place for the description of the format is "{0}".
    public string WrongDescribedFormat { get; set; } = "Use the format that this field requires: {0}";

    public string TooLong { get; set; } = "Enter a shorter text.";

    public string TooShort { get; set; } = "Enter a longer text.";

    // The place for the smallest value is "{0}".
    public string TooSmall { get; set; } = "The value must be {0} or more.";

    // The place for the largest value is "{0}".
    public string TooLarge { get; set; } = "The value must be {0} or less.";

    public string WrongStep { get; set; } = "Enter one of the values that this field allows.";

    public string WrongValue { get; set; } = "Enter a valid value.";
}
