using System;
using Std.Html.Dom.Elements;

namespace Std.Html.Dom.Forms;

// Tells the user in English what is wrong with a value. The host can replace the texts.
internal static class ValidationMessages
{
    // Several things can be wrong, and the first one in this order counts.
    public static string GetMessage(FormFieldElement field, ValidityProblems problems)
    {
        if (problems.HasFlag(ValidityProblems.ValueMissing))
        {
            return GetMissingMessage(field);
        }

        if (problems.HasFlag(ValidityProblems.TypeMismatch))
        {
            return field is InputElement { FieldKind: FieldKind.WebAddress }
                ? "Enter a web address."
                : "Enter an email address.";
        }

        if (problems.HasFlag(ValidityProblems.PatternMismatch))
        {
            return field.Title is ""
                ? "Use the format that this field requires."
                : $"Use the format that this field requires: {field.Title}";
        }

        if (problems.HasFlag(ValidityProblems.TooLong))
        {
            return "Enter a shorter text.";
        }

        if (problems.HasFlag(ValidityProblems.TooShort))
        {
            return "Enter a longer text.";
        }

        if (problems.HasFlag(ValidityProblems.RangeUnderflow))
        {
            return $"The value must be {(field as InputElement)?.Minimum} or more.";
        }

        if (problems.HasFlag(ValidityProblems.RangeOverflow))
        {
            return $"The value must be {(field as InputElement)?.Maximum} or less.";
        }

        if (problems.HasFlag(ValidityProblems.StepMismatch))
        {
            return "Enter one of the values that this field allows.";
        }

        return problems.HasFlag(ValidityProblems.BadInput)
            ? "Enter a valid value."
            : throw new ArgumentOutOfRangeException(nameof(problems), problems, "The problem is not defined.");
    }

    private static string GetMissingMessage(FormFieldElement field)
    {
        return field switch
        {
            SelectElement => "Choose an item from the list.",
            InputElement { FieldKind: FieldKind.CheckBox } => "Check this box to continue.",
            InputElement { FieldKind: FieldKind.RadioButton } => "Choose one of these options.",
            InputElement { FieldKind: FieldKind.File } => "Choose a file.",
            _ => "Fill out this field.",
        };
    }
}
