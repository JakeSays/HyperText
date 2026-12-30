using HyperText.Dom.Addresses;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// What can be wrong with the value.
public sealed partial class InputElement
{
    // Whether the user typed something that is not a value of this type, such as a word in a field for numbers. The value
    // itself is empty then.
    internal bool HasBadInput { get; set; }

    private protected override bool CanValidate => !(FieldKind is FieldKind.Hidden or FieldKind.Reset or FieldKind.Button || IsActuallyReadOnly);

    private bool IsActuallyReadOnly => IsReadOnly && FieldRules.CanBeReadOnly(FieldKind);

    private protected override ValidityProblems FindProblems()
    {
        var kind = FieldKind;
        var value = Value;
        var problems = IsValueMissing(kind, value)
            ? ValidityProblems.ValueMissing
            : ValidityProblems.None;
        if (HasBadInput && value is "")
        {
            problems |= ValidityProblems.BadInput;
        }

        if (value is "")
        {
            return problems;
        }

        if (FieldRules.IsText(kind))
        {
            problems |= FindTextProblems(kind, value) | FindLengthProblems(MinimumLength, MaximumLength);
        }

        return FieldRules.IsNumeric(kind)
            ? problems | FindRangeProblems(kind, value)
            : problems;
    }

    private bool IsValueMissing(FieldKind kind, string value)
    {
        if (kind is FieldKind.RadioButton)
        {
            return RadioGroups.IsRequired(this) && RadioGroups.FindChecked(this) is null;
        }

        if (!IsRequired || !FieldRules.CanBeRequired(kind))
        {
            return false;
        }

        if (kind is FieldKind.CheckBox)
        {
            return !IsChecked;
        }

        return kind is FieldKind.File
            ? Files.IsEmpty
            : value is "" && !IsActuallyReadOnly && !IsActuallyDisabled;
    }

    private ValidityProblems FindTextProblems(FieldKind kind, string value)
    {
        var problems = ValidityProblems.None;
        var hasSeveralValues = kind is FieldKind.MailAddress && IsMultiple;
        var values = hasSeveralValues
            ? value.Split(',')
            : [value];
        var pattern = GetAttribute(HtmlAttribute.Pattern) is { } text
            ? ValuePattern.GetPattern(text, Document.Host)
            : null;
        foreach (var item in values)
        {
            if ((kind is FieldKind.WebAddress && WebAddress.Parse(item) is null) || (kind is FieldKind.MailAddress && !MailAddressRules.IsValid(item)))
            {
                problems |= ValidityProblems.TypeMismatch;
            }

            if (pattern?.IsMatch(item) is false)
            {
                problems |= ValidityProblems.PatternMismatch;
            }
        }

        return problems;
    }

    private ValidityProblems FindRangeProblems(FieldKind kind, string value)
    {
        if (FieldRules.ConvertToNumber(kind, value) is not { } number)
        {
            return ValidityProblems.None;
        }

        var range = CreateStepRange();
        var isTooSmall = number < range.Minimum;
        var isTooLarge = number > range.Maximum;

        // A range of times can include midnight, such as from 23:00 to 01:00. Then only the times between its ends are wrong.
        if (kind is FieldKind.Time && range.Maximum < range.Minimum)
        {
            isTooSmall = isTooSmall && isTooLarge;
            isTooLarge = isTooSmall;
        }

        var problems = ValidityProblems.None;
        if (isTooSmall)
        {
            problems |= ValidityProblems.RangeUnderflow;
        }

        if (isTooLarge)
        {
            problems |= ValidityProblems.RangeOverflow;
        }

        if (range.IsStepMismatch(number))
        {
            problems |= ValidityProblems.StepMismatch;
        }

        return problems;
    }
}
