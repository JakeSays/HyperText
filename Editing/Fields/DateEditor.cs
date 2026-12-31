// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Layout.Forms;

namespace HyperText.Editing.Fields;

// Changes the parts of a date or a time with the keyboard. One of the parts is the current one.
internal sealed class DateEditor
{
    private const string PartSeparators = "/-.:, ";

    private readonly FieldTexts _texts;
    private readonly TypeAhead _typeAhead = new();

    // The digits that the user has typed into the current part since the focus is there
    private string _digits = "";

    // The number of the current part
    private int _index;

    public InputElement Field { get; }

    public bool IsEditable => !Field.IsReadOnly;

    // The name of the current part in style sheets, or null
    public string? CurrentName => CurrentPart?.Name;

    // The parts that the user can change, in the order on the screen
    private ImmutableArray<DateFieldPart> Parts => [.. DateFieldFormat.CreateParts(Field, _texts).Where(static part => !part.IsLiteral)];

    // Null if the host has defined a format that does not contain any parts.
    private DateFieldPart? CurrentPart => Parts is var parts && _index < parts.Length
        ? parts[_index]
        : null;

    public DateEditor(InputElement field, FieldTexts texts)
    {
        Field = field;
        _texts = texts;
    }

    // Goes to the part with a name of style sheets. The result is false if the field does not have
    // such a part.
    public bool MoveTo(string name)
    {
        var parts = Parts;
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Name == name)
            {
                ChangeIndex(i);
                return true;
            }
        }

        return false;
    }

    public void MoveToLast()
    {
        ChangeIndex(int.Max(0, Parts.Length - 1));
    }

    // Goes to the part before or after the current one. The result is false at the end of the
    // field.
    public bool Move(int distance)
    {
        var index = _index + distance;
        if (index < 0 || index >= Parts.Length)
        {
            return false;
        }

        ChangeIndex(index);
        return true;
    }

    // The user leaves the current part. A number such as zero is only possible while the user types
    // the next digit.
    public void Complete()
    {
        _typeAhead.Reset();
        if (_digits.Length == 0)
        {
            return;
        }

        _digits = "";
        if (CurrentPart?.Unit is { } unit && Field.DateParts.Find(unit) < GetMinimum(unit))
        {
            Change(unit, GetMinimum(unit));
        }
    }

    // Adds a digit to the current part, or finds a name with this letter. After the last possible
    // digit, the next part is the current one.
    public void Type(string text)
    {
        if (!IsEditable)
        {
            return;
        }

        foreach (var character in text)
        {
            if (CurrentPart is not { Unit: { } unit } part)
            {
                return;
            }

            if (PartSeparators.Contains(character, StringComparison.Ordinal))
            {
                if (_digits.Length > 0)
                {
                    Move(1);
                }
            }
            else if (!part.Names.IsEmpty)
            {
                TypeLetter(part, unit, character);
            }
            else if (CharUnicodeInfo.GetDecimalDigitValue(character) is >= 0 and var digit)
            {
                TypeDigit(part, unit, digit);
            }
        }
    }

    // Increases or decreases the current part. After the last number, the first one follows.
    public void Step(int direction)
    {
        if (!IsEditable || CurrentPart is not { Unit: { } unit } part)
        {
            return;
        }

        var minimum = GetMinimum(unit);
        var maximum = part.Names.IsEmpty
            ? part.Maximum
            : part.Names.Length + minimum - 1;
        Field.LimitPart(unit, ref minimum, ref maximum);
        var step = Field.FindPartStep(unit, out var stepBase);
        var current = Field.DateParts.Find(unit);

        // An empty year starts with the current one.
        int? start = unit is DatePart.Year
            ? int.Clamp(DateTime.Now.Year, minimum, maximum)
            : null;
        _digits = "";
        int number;
        if (direction > 0)
        {
            number = RoundUp(current + 1 ?? start ?? minimum, step, stepBase);
            number = number < minimum || number > maximum
                ? RoundUp(minimum, step, stepBase)
                : number;
        }
        else
        {
            number = RoundDown(current - 1 ?? start ?? maximum, step, stepBase);
            number = number < minimum || number > maximum
                ? RoundDown(maximum, step, stepBase)
                : number;
        }

        Change(unit, number);
    }

    // Removes the number of the current part.
    public void Clear()
    {
        if (IsEditable && CurrentPart?.Unit is { } unit)
        {
            _digits = "";
            Change(unit, null);
        }
    }

    // Replaces the whole value, which has to be valid or empty.
    public void Replace(string value)
    {
        _digits = "";
        if (IsEditable && Field.ChangeDateByUser(DateParts.Parse(Field.FieldKind, value, Field.CountsSeconds, Field.CountsMilliseconds)))
        {
            Field.ReportChangeByUser();
        }
    }

    private static int GetMinimum(DatePart unit)
    {
        return unit is DatePart.Year or DatePart.Month or DatePart.Week or DatePart.Day or DatePart.HourOfHalf
            ? 1
            : 0;
    }

    private static int RoundUp(int number, int step, int stepBase)
    {
        return -RoundDown(-number, step, -stepBase);
    }

    private static int RoundDown(int number, int step, int stepBase)
    {
        var remainder = (number - stepBase) % step;
        return remainder < 0
            ? number - remainder - step
            : number - remainder;
    }

    private void ChangeIndex(int index)
    {
        Complete();
        _index = index;
    }

    private void TypeDigit(DateFieldPart part, DatePart unit, int digit)
    {
        const int Base = 10;
        var maximumLength = int.Max(part.DigitCount, part.Maximum.ToString(CultureInfo.InvariantCulture).Length);
        if (_digits.Length >= maximumLength)
        {
            _digits = _digits[1..];
        }

        _digits += digit.ToString(CultureInfo.InvariantCulture);
        var number = int.Parse(_digits, CultureInfo.InvariantCulture);
        Change(unit, int.Min(number, part.Maximum));

        // Another digit would lead to a number that is too large.
        if (_digits.Length >= maximumLength || number * Base > part.Maximum)
        {
            Move(1);
        }
    }

    // The user can also type the number of the name.
    private void TypeLetter(DateFieldPart part, DatePart unit, char letter)
    {
        var minimum = GetMinimum(unit);
        if (CharUnicodeInfo.GetDecimalDigitValue(letter) is >= 0 and var digit)
        {
            if (digit > 0 && digit <= part.Names.Length)
            {
                Change(unit, digit - 1 + minimum);
            }

            return;
        }

        if (unit is DatePart.DayHalf)
        {
            // There are only two names, so each letter stands for itself.
            _typeAhead.Reset();
        }

        var current = Field.DateParts.Find(unit) - minimum ?? -1;
        if (_typeAhead.Find(letter.ToString(), [.. part.Names], current) is { } index)
        {
            Change(unit, index + minimum);
        }
    }

    private void Change(DatePart unit, int? number)
    {
        if (Field.ChangeDateByUser(Field.DateParts.With(unit, number)))
        {
            Field.ReportChangeByUser();
        }
    }
}
