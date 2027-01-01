using System.Globalization;
using HyperText.Dom.Forms;
using HyperText.Layout.Forms;

namespace HyperText.Ui.Common.Fields;

/// <summary>
/// The words that form fields contain in addition to the content of the document, and those that
/// the user sees while filling out a form. They are in English unless the host changes them. A
/// change counts for documents that the control loads afterward.
/// </summary>
public sealed class FieldLabels : FieldTexts
{
    /// <summary>The title of the dialog box for a directory.</summary>
    public string ChooseFolder { get; set; } = "Choose Folder";

    /// <summary>The filter for images in the dialog box for files.</summary>
    public string ImageFiles { get; set; } = "Image files";

    /// <summary>The filter for sounds in the dialog box for files.</summary>
    public string AudioFiles { get; set; } = "Audio files";

    /// <summary>The filter for videos in the dialog box for files.</summary>
    public string VideoFiles { get; set; } = "Video files";

    /// <summary>The filter for all other types of files that a field allows.</summary>
    public string AcceptedFiles { get; set; } = "Accepted files";

    /// <summary>The filter that displays all files.</summary>
    public string AllFiles { get; set; } = "All files";

    /// <summary>The part of red in a color.</summary>
    public string Red { get; set; } = "Red";

    /// <summary>The part of green in a color.</summary>
    public string Green { get; set; } = "Green";

    /// <summary>The part of blue in a color.</summary>
    public string Blue { get; set; } = "Blue";

    /// <summary>
    /// How opaque a color is. This only appears if a field allows transparent colors.
    /// </summary>
    public string Opacity { get; set; } = "Opacity";

    /// <summary>The hexadecimal number of a color.</summary>
    public string ColorCode { get; set; } = "Code";

    /// <summary>The button that removes a date.</summary>
    public string ClearDate { get; set; } = "Clear";

    /// <summary>The button that chooses the current day.</summary>
    public string Today { get; set; } = "Today";

    /// <summary>The button that chooses the current week.</summary>
    public string ThisWeek { get; set; } = "This week";

    /// <summary>The button that chooses the current month.</summary>
    public string ThisMonth { get; set; } = "This month";

    /// <summary>The button that chooses the current time.</summary>
    public string Now { get; set; } = "Now";

    /// <summary>The list with the hours of a day.</summary>
    public string Hours { get; set; } = "Hours";

    /// <summary>The list with the minutes of an hour.</summary>
    public string Minutes { get; set; } = "Minutes";

    /// <summary>The list with the seconds of a minute.</summary>
    public string Seconds { get; set; } = "Seconds";

    /// <summary>A required field is empty.</summary>
    public string MissingValue
    {
        get => Problems.MissingValue;
        set => Problems.MissingValue = value;
    }

    /// <summary>The user has not chosen an option of a required list.</summary>
    public string MissingOption
    {
        get => Problems.MissingOption;
        set => Problems.MissingOption = value;
    }

    /// <summary>A required check box is off.</summary>
    public string UncheckedBox
    {
        get => Problems.UncheckedBox;
        set => Problems.UncheckedBox = value;
    }

    /// <summary>All radio buttons of a required group are off.</summary>
    public string MissingChoice
    {
        get => Problems.MissingChoice;
        set => Problems.MissingChoice = value;
    }

    /// <summary>The user has not chosen a required file.</summary>
    public string MissingFile
    {
        get => Problems.MissingFile;
        set => Problems.MissingFile = value;
    }

    /// <summary>The text is not a URI.</summary>
    public string WrongUri
    {
        get => Problems.WrongUri;
        set => Problems.WrongUri = value;
    }

    /// <summary>The text is not a mail address.</summary>
    public string WrongMailAddress
    {
        get => Problems.WrongMailAddress;
        set => Problems.WrongMailAddress = value;
    }

    /// <summary>
    /// The text does not have the required format, and the message does not describe this format.
    /// </summary>
    public string WrongFormat
    {
        get => Problems.WrongFormat;
        set => Problems.WrongFormat = value;
    }

    /// <summary>
    /// The text does not have the required format. The place for its description in the message is
    /// <c>{0}</c>.
    /// </summary>
    public string WrongDescribedFormat
    {
        get => Problems.WrongDescribedFormat;
        set => Problems.WrongDescribedFormat = value;
    }

    /// <summary>The text is too long.</summary>
    public string TooLong
    {
        get => Problems.TooLong;
        set => Problems.TooLong = value;
    }

    /// <summary>The text is too short.</summary>
    public string TooShort
    {
        get => Problems.TooShort;
        set => Problems.TooShort = value;
    }

    /// <summary>
    /// The number or the date is too small. The place for the smallest one is <c>{0}</c>.
    /// </summary>
    public string TooSmall
    {
        get => Problems.TooSmall;
        set => Problems.TooSmall = value;
    }

    /// <summary>
    /// The number or the date is too large. The place for the largest one is <c>{0}</c>.
    /// </summary>
    public string TooLarge
    {
        get => Problems.TooLarge;
        set => Problems.TooLarge = value;
    }

    /// <summary>The number or the date is between two allowed values.</summary>
    public string WrongStep
    {
        get => Problems.WrongStep;
        set => Problems.WrongStep = value;
    }

    /// <summary>The text is not a number, or the date is incomplete.</summary>
    public string WrongValue
    {
        get => Problems.WrongValue;
        set => Problems.WrongValue = value;
    }

    internal ValidationTexts Problems { get; } = new();

    /// <summary>Creates English labels. The culture is that of the current thread.</summary>
    public FieldLabels()
    {
        Culture = CultureInfo.CurrentCulture;
    }
}
