using System;

namespace HyperText.Dom.Forms;

// What the HTML Standard says about each type of the "input" element.
internal static class FieldRules
{
    public static FieldKind GetKind(string type)
    {
        return type switch
        {
            "hidden" => FieldKind.Hidden,
            "text" => FieldKind.Text,
            "search" => FieldKind.Search,
            "tel" => FieldKind.Telephone,
            "url" => FieldKind.WebAddress,
            "email" => FieldKind.MailAddress,
            "password" => FieldKind.Password,
            "date" => FieldKind.Date,
            "month" => FieldKind.Month,
            "week" => FieldKind.Week,
            "time" => FieldKind.Time,
            "datetime-local" => FieldKind.LocalDateTime,
            "number" => FieldKind.Number,
            "range" => FieldKind.Range,
            "color" => FieldKind.Color,
            "checkbox" => FieldKind.CheckBox,
            "radio" => FieldKind.RadioButton,
            "file" => FieldKind.File,
            "submit" => FieldKind.Submit,
            "image" => FieldKind.Image,
            "reset" => FieldKind.Reset,
            "button" => FieldKind.Button,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "The type is not defined."),
        };
    }

    public static FieldValueMode GetValueMode(FieldKind kind)
    {
        switch (kind)
        {
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.WebAddress:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
            case FieldKind.LocalDateTime:
            case FieldKind.Number:
            case FieldKind.Range:
            case FieldKind.Color:
                return FieldValueMode.Value;
            case FieldKind.Hidden:
            case FieldKind.Submit:
            case FieldKind.Image:
            case FieldKind.Reset:
            case FieldKind.Button:
                return FieldValueMode.Attribute;
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
                return FieldValueMode.AttributeOrOn;
            case FieldKind.File:
                return FieldValueMode.FileName;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The type is not defined.");
        }
    }

    // The types whose value is free text. They have a limit for the length and a pattern.
    public static bool IsText(FieldKind kind)
    {
        return kind is FieldKind.Text or FieldKind.Search or FieldKind.Telephone or FieldKind.WebAddress or FieldKind.MailAddress or FieldKind.Password;
    }

    // For historical reasons, code cannot access the selection in a field for mail addresses.
    public static bool HasSelection(FieldKind kind)
    {
        return kind is not FieldKind.MailAddress && IsText(kind);
    }

    // The types that stand for a number, which includes dates.
    public static bool IsNumeric(FieldKind kind)
    {
        return IsDate(kind) || kind is FieldKind.Number or FieldKind.Range;
    }

    public static bool IsDate(FieldKind kind)
    {
        return kind is FieldKind.Date or FieldKind.Month or FieldKind.Week or FieldKind.Time or FieldKind.LocalDateTime;
    }

    public static bool CanBeReadOnly(FieldKind kind)
    {
        return IsText(kind) || IsDate(kind) || kind is FieldKind.Number;
    }

    public static bool CanBeRequired(FieldKind kind)
    {
        return CanBeReadOnly(kind) || kind is FieldKind.CheckBox or FieldKind.RadioButton or FieldKind.File;
    }

    // Whether the "list" attribute has an effect.
    public static bool CanHaveSuggestions(FieldKind kind)
    {
        return IsNumeric(kind) || kind is FieldKind.Color || (IsText(kind) && kind is not FieldKind.Password);
    }

    // The number for a value, which is in milliseconds for dates and in months for a month. Null means that the text is
    // not a value of this type.
    public static double? ConvertToNumber(FieldKind kind, string text)
    {
        switch (kind)
        {
            case FieldKind.Date:
                return DateRules.ParseDate(text);
            case FieldKind.Month:
                return DateRules.ParseMonth(text);
            case FieldKind.Week:
                return DateRules.ParseWeek(text);
            case FieldKind.Time:
                return DateRules.ParseTime(text);
            case FieldKind.LocalDateTime:
                return DateRules.ParseDateTime(text);
            case FieldKind.Number:
            case FieldKind.Range:
                return NumberRules.ParseNumber(text);
            case FieldKind.Hidden:
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.WebAddress:
            case FieldKind.MailAddress:
            case FieldKind.Password:
            case FieldKind.Color:
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
            case FieldKind.File:
            case FieldKind.Submit:
            case FieldKind.Image:
            case FieldKind.Reset:
            case FieldKind.Button:
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The type is not defined.");
        }
    }

    // The opposite of the method above, for the types that stand for a number. The text is empty if the date is too early
    // or too late.
    public static string ConvertToText(FieldKind kind, double number)
    {
        if (kind is FieldKind.Number or FieldKind.Range)
        {
            return NumberRules.Format(number);
        }

        // Dates beyond this limit do not exist anyway.
        if (double.Abs(number) > DateRules.MaximumTime)
        {
            return "";
        }

        var time = (long)double.Floor(number);
        return kind switch
        {
            FieldKind.Date => DateRules.FormatDate(time),
            FieldKind.Month => DateRules.FormatMonth(time),
            FieldKind.Week => DateRules.FormatWeek(time),
            FieldKind.Time => DateRules.FormatTime(time),
            FieldKind.LocalDateTime => DateRules.FormatDateTime(time),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The type does not stand for a number."),
        };
    }

    // Changes a value so that it is valid for its type. The types "range" and "email" need more than the text itself.
    public static string Sanitize(FieldKind kind, string value)
    {
        switch (kind)
        {
            case FieldKind.Text:
            case FieldKind.Search:
            case FieldKind.Telephone:
            case FieldKind.Password:
                return RemoveLineBreaks(value);
            case FieldKind.WebAddress:
            case FieldKind.MailAddress:
                return AsciiWhiteSpace.Trim(RemoveLineBreaks(value));
            case FieldKind.Date:
            case FieldKind.Month:
            case FieldKind.Week:
            case FieldKind.Time:
                return ConvertToNumber(kind, value) is null
                    ? ""
                    : value;
            case FieldKind.LocalDateTime:
                return DateRules.ParseDateTime(value) is { } time
                    ? DateRules.FormatDateTime(time)
                    : "";
            case FieldKind.Number:
            case FieldKind.Range:
                return NumberRules.IsNumber(value)
                    ? value
                    : "";
            case FieldKind.Color:
                return IsSimpleColor(value)
                    ? AsciiLetters.ToLower(value)
                    : "#000000";
            case FieldKind.Hidden:
            case FieldKind.CheckBox:
            case FieldKind.RadioButton:
            case FieldKind.File:
            case FieldKind.Submit:
            case FieldKind.Image:
            case FieldKind.Reset:
            case FieldKind.Button:
                return value;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, "The type is not defined.");
        }
    }

    private static string RemoveLineBreaks(string text)
    {
        return text.AsSpan().ContainsAny('\r', '\n')
            ? text.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal)
            : text;
    }

    private static bool IsSimpleColor(string text)
    {
        return text is ['#', _, _, _, _, _, _] && !text.AsSpan(1).ContainsAnyExcept("0123456789abcdefABCDEF");
    }
}
