using System;
using System.Globalization;

namespace HyperText.Layout.Forms;

/// <summary>
/// The words that form fields contain in addition to the content of the document. They are in
/// English unless an application changes them.
/// </summary>
public class FieldTexts
{
    // Static fields get their values one after the other, so this has to be the first one.
    private static readonly CultureInfo EnglishCulture = FindEnglishCulture();

    internal static readonly FieldTexts English = new();

    /// <summary>
    /// The culture for the order of the parts of a date, and for the names of the months. The
    /// default is English.
    /// </summary>
    public CultureInfo Culture { get; set; } = EnglishCulture;

    /// <summary>What a date field displays while the day is missing.</summary>
    public string DayHint { get; set; } = "dd";

    /// <summary>What a date field displays while the month is missing.</summary>
    public string MonthHint { get; set; } = "mm";

    /// <summary>What a date field displays while the year is missing.</summary>
    public string YearHint { get; set; } = "yyyy";

    /// <summary>
    /// The content of a field for a week. The letters <c>w</c> and <c>y</c> stand for the week and
    /// the year, and other text is in quotation marks.
    /// </summary>
    public string WeekPattern { get; set; } = "'Week' w, y";

    /// <summary>
    /// The text between a date and a time in a field with both. As in Chrome, the comma is missing
    /// on Windows.
    /// </summary>
    public string DateTimeSeparator { get; set; } = OperatingSystem.IsWindows()
        ? " "
        : ", ";

    /// <summary>The button that submits a form.</summary>
    public string Submit { get; set; } = "Submit";

    /// <summary>The button that resets a form.</summary>
    public string Reset { get; set; } = "Reset";

    /// <summary>The button of a field for one file, and the title of the dialog box.</summary>
    public string ChooseFile { get; set; } = "Choose File";

    /// <summary>The button of a field for several files, and the title of the dialog box.</summary>
    public string ChooseFiles { get; set; } = "Choose Files";

    /// <summary>What a field displays while the user has not chosen a file.</summary>
    public string NoFile { get; set; } = "No file chosen";

    /// <summary>
    /// What a field with several files displays. The place for their number is <c>{0}</c>.
    /// </summary>
    public string SeveralFiles { get; set; } = "{0} files";

    /// <summary>
    /// What a small list with several choices displays. The place for the number of selected
    /// options is <c>{0}</c>.
    /// </summary>
    public string SeveralOptions { get; set; } = "{0} selected";

    /// <summary>The title of an element <c>details</c> whose summary is missing.</summary>
    public string Details { get; set; } = "Details";

    internal static string Insert(string text, int number)
    {
        return string.Format(CultureInfo.CurrentCulture, text, number);
    }

    // An application can leave out all cultures to become smaller. The invariant one is nearly
    // equal to the English one.
    private static CultureInfo FindEnglishCulture()
    {
        const string Name = "en-US";
        try
        {
            return CultureInfo.GetCultureInfo(Name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
