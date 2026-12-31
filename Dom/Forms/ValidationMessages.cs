using System;
using System.Globalization;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Forms;

// The messages for the user about what is wrong with a value. The host can replace the texts.
internal static class ValidationMessages
{
    // Several things can be wrong, and the first one in this order counts.
    public static string GetMessage(FormFieldElement field, ValidityProblems problems, ValidationTexts texts)
    {
        if (problems.HasFlag(ValidityProblems.ValueMissing))
        {
            return GetMissingMessage(field, texts);
        }

        if (problems.HasFlag(ValidityProblems.TypeMismatch))
        {
            return field is InputElement { FieldKind: FieldKind.Uri }
                ? texts.WrongUri
                : texts.WrongMailAddress;
        }

        if (problems.HasFlag(ValidityProblems.PatternMismatch))
        {
            return field.Title is ""
                ? texts.WrongFormat
                : Insert(texts.WrongDescribedFormat, field.Title);
        }

        if (problems.HasFlag(ValidityProblems.TooLong))
        {
            return texts.TooLong;
        }

        if (problems.HasFlag(ValidityProblems.TooShort))
        {
            return texts.TooShort;
        }

        if (problems.HasFlag(ValidityProblems.RangeUnderflow))
        {
            return Insert(texts.TooSmall, (field as InputElement)?.Minimum);
        }

        if (problems.HasFlag(ValidityProblems.RangeOverflow))
        {
            return Insert(texts.TooLarge, (field as InputElement)?.Maximum);
        }

        if (problems.HasFlag(ValidityProblems.StepMismatch))
        {
            return texts.WrongStep;
        }

        return problems.HasFlag(ValidityProblems.BadInput)
            ? texts.WrongValue
            : throw new ArgumentOutOfRangeException(nameof(problems), problems, "The problem is not defined.");
    }

    private static string GetMissingMessage(FormFieldElement field, ValidationTexts texts)
    {
        return field switch
        {
            SelectElement => texts.MissingOption,
            InputElement { FieldKind: FieldKind.CheckBox } => texts.UncheckedBox,
            InputElement { FieldKind: FieldKind.RadioButton } => texts.MissingChoice,
            InputElement { FieldKind: FieldKind.File } => texts.MissingFile,
            _ => texts.MissingValue,
        };
    }

    private static string Insert(string text, string? content)
    {
        return string.Format(CultureInfo.CurrentCulture, text, content);
    }
}
