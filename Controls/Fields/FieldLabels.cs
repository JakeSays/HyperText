using System.Globalization;
using Std.Html.Dom.Forms;
using Std.Html.Layout.Forms;

namespace Std.Html.Controls.Fields;

/// <summary>
/// The words that form fields contain in addition to the content of the message, and those that the user sees while filling out a form. They are in
/// English unless the host changes them. A change counts for messages that the control loads afterward.
/// </summary>
public sealed class FieldLabels
{
    /// <summary>The culture for the order of the parts of a date, and for the names of the months. The default is that of the current thread.</summary>
    public CultureInfo Culture
    {
        get => Texts.Culture;
        set => Texts.Culture = value;
    }

    /// <summary>What a date field displays while the day is missing.</summary>
    public string DayHint
    {
        get => Texts.DayHint;
        set => Texts.DayHint = value;
    }

    /// <summary>What a date field displays while the month is missing.</summary>
    public string MonthHint
    {
        get => Texts.MonthHint;
        set => Texts.MonthHint = value;
    }

    /// <summary>What a date field displays while the year is missing.</summary>
    public string YearHint
    {
        get => Texts.YearHint;
        set => Texts.YearHint = value;
    }

    /// <summary>
    /// The content of a field for a week. The letters <c>w</c> and <c>y</c> stand for the week and the year, and other text is in quotation marks.
    /// </summary>
    public string WeekPattern
    {
        get => Texts.WeekPattern;
        set => Texts.WeekPattern = value;
    }

    /// <summary>The text between a date and a time in a field with both.</summary>
    public string DateTimeSeparator
    {
        get => Texts.DateTimeSeparator;
        set => Texts.DateTimeSeparator = value;
    }

    /// <summary>The button that submits a form.</summary>
    public string Submit
    {
        get => Texts.Submit;
        set => Texts.Submit = value;
    }

    /// <summary>The button that resets a form.</summary>
    public string Reset
    {
        get => Texts.Reset;
        set => Texts.Reset = value;
    }

    /// <summary>The button of a field for one file, and the title of the dialog box.</summary>
    public string ChooseFile
    {
        get => Texts.ChooseFile;
        set => Texts.ChooseFile = value;
    }

    /// <summary>The button of a field for several files, and the title of the dialog box.</summary>
    public string ChooseFiles
    {
        get => Texts.ChooseFiles;
        set => Texts.ChooseFiles = value;
    }

    /// <summary>What a field displays while the user has not chosen a file.</summary>
    public string NoFile
    {
        get => Texts.NoFile;
        set => Texts.NoFile = value;
    }

    /// <summary>What a field with several files displays. The place for their number is <c>{0}</c>.</summary>
    public string SeveralFiles
    {
        get => Texts.SeveralFiles;
        set => Texts.SeveralFiles = value;
    }

    /// <summary>What a small list with several choices displays. The place for the number of selected options is <c>{0}</c>.</summary>
    public string SeveralOptions
    {
        get => Texts.SeveralOptions;
        set => Texts.SeveralOptions = value;
    }

    /// <summary>The title of an element <c>details</c> whose summary is missing.</summary>
    public string Details
    {
        get => Texts.Details;
        set => Texts.Details = value;
    }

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

    /// <summary>The text is not a web address.</summary>
    public string WrongWebAddress
    {
        get => Problems.WrongWebAddress;
        set => Problems.WrongWebAddress = value;
    }

    /// <summary>The text is not a mail address.</summary>
    public string WrongMailAddress
    {
        get => Problems.WrongMailAddress;
        set => Problems.WrongMailAddress = value;
    }

    /// <summary>The text does not have the required format, and the message does not describe this format.</summary>
    public string WrongFormat
    {
        get => Problems.WrongFormat;
        set => Problems.WrongFormat = value;
    }

    /// <summary>The text does not have the required format. The place for its description in the message is <c>{0}</c>.</summary>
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

    /// <summary>The number or the date is too small. The place for the smallest one is <c>{0}</c>.</summary>
    public string TooSmall
    {
        get => Problems.TooSmall;
        set => Problems.TooSmall = value;
    }

    /// <summary>The number or the date is too large. The place for the largest one is <c>{0}</c>.</summary>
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

    internal FieldTexts Texts { get; } = new() { Culture = CultureInfo.CurrentCulture };

    internal ValidationTexts Problems { get; } = new();
}
