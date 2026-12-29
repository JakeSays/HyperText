using System;
using System.Globalization;

namespace Std.Html.Layout.Forms;

// The words that the browser itself puts into form fields. An application in another language replaces them.
internal sealed class FieldTexts
{
    // Static fields get their values one after the other, so this has to be the first one.
    private static readonly CultureInfo EnglishCulture = FindEnglishCulture();

    public static readonly FieldTexts English = new();

    // The order of the parts of a date, and the names of the months
    public CultureInfo Culture { get; set; } = EnglishCulture;

    public string DayHint { get; set; } = "dd";

    public string MonthHint { get; set; } = "mm";

    public string YearHint { get; set; } = "yyyy";

    // The letters "w" and "y" stand for the week and the year.
    public string WeekPattern { get; set; } = "'Week' w, y";

    // What is between a date and a time. As in Chrome, the comma is missing on Windows.
    public string DateTimeSeparator { get; set; } = OperatingSystem.IsWindows()
        ? " "
        : ", ";

    public string Submit { get; set; } = "Submit";

    public string Reset { get; set; } = "Reset";

    public string ChooseFile { get; set; } = "Choose File";

    public string ChooseFiles { get; set; } = "Choose Files";

    public string NoFile { get; set; } = "No file chosen";

    // The place for the number is "{0}".
    public string SeveralFiles { get; set; } = "{0} files";

    // What a list displays if the number of selected options is not one.
    public string SeveralOptions { get; set; } = "{0} selected";

    // The title of a "details" element whose summary is missing
    public string Details { get; set; } = "Details";

    public static string Insert(string text, int number)
    {
        return string.Format(CultureInfo.CurrentCulture, text, number);
    }

    // An application can leave out all cultures to become smaller. The invariant one is nearly equal to the English one.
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
