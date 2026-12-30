// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;

namespace HyperText.Layout.Forms;

// Divides the text of a field for a date or a time into its parts, in the order that is usual in the language of the user. An
// empty part displays a hint such as "mm".
internal sealed class DateFieldFormat
{
    private const string LiteralName = "-webkit-datetime-edit-text";
    private const string ShortHint = "--";
    private const string MillisecondHint = "---";
    private const string YearHint = "----";
    private const int LargestDay = 31;
    private const int LargestMonth = 12;
    private const int LargestWeek = 53;
    private const int LargestYear = 275760;
    private const int LargestHour = 23;
    private const int LargestSixtieth = 59;
    private const int LargestMillisecond = 999;
    private const int Noon = 12;
    private const int FullMonthLength = 4;
    private const int ShortMonthLength = 3;
    private const int UsualDigitCount = 2;

    private readonly ImmutableArray<DateFieldPart>.Builder _parts = ImmutableArray.CreateBuilder<DateFieldPart>();
    private readonly InputElement _input;
    private readonly DateParts _date;
    private readonly FieldTexts _texts;
    private readonly DateTimeFormatInfo _format;

    private DateFieldFormat(InputElement input, FieldTexts texts)
    {
        _input = input;
        _date = input.DateParts;
        _texts = texts;
        _format = FindFormat(texts.Culture);
    }

    public static ImmutableArray<DateFieldPart> CreateParts(InputElement input, FieldTexts texts)
    {
        var format = new DateFieldFormat(input, texts);
        format.AddParts(format.FindPattern());
        return format._parts.DrainToImmutable();
    }

    // HTML only knows the Gregorian calendar, but some countries usually have another one.
    private static DateTimeFormatInfo FindFormat(CultureInfo culture)
    {
        if (culture.DateTimeFormat.Calendar is GregorianCalendar)
        {
            return culture.DateTimeFormat;
        }

        if (culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault() is not { } calendar)
        {
            return DateTimeFormatInfo.InvariantInfo;
        }

        var format = (DateTimeFormatInfo)culture.DateTimeFormat.Clone();
        format.Calendar = calendar;
        return format;
    }

    private string FindPattern()
    {
        var timePattern = _input.CountsSeconds
            ? _format.LongTimePattern
            : _format.ShortTimePattern;
        return _input.FieldKind switch
        {
            FieldKind.Date => _format.ShortDatePattern,
            FieldKind.Month => _format.YearMonthPattern,
            FieldKind.Week => _texts.WeekPattern,
            FieldKind.Time => timePattern,
            FieldKind.LocalDateTime => _format.ShortDatePattern + _texts.DateTimeSeparator + timePattern,
            _ => throw new InvalidOperationException($"The field '{_input.FieldKind}' does not contain a date."),
        };
    }

    private void AddParts(string pattern)
    {
        var literal = new StringBuilder();
        var i = 0;
        while (i < pattern.Length)
        {
            var character = pattern[i];
            if (character is '\'' or '"')
            {
                var end = pattern.IndexOf(character, i + 1);
                end = end < 0
                    ? pattern.Length
                    : end;
                literal.Append(pattern.AsSpan(i + 1, end - i - 1));
                i = end + 1;
                continue;
            }

            if (!"dMywHhmst".Contains(character, StringComparison.Ordinal))
            {
                literal.Append(character);
                i++;
                continue;
            }

            var length = 1;
            while (i + length < pattern.Length && pattern[i + length] == character)
            {
                length++;
            }

            AddLiteral(literal);
            AddField(character, length);
            i += length;
        }

        AddLiteral(literal);
    }

    private void AddLiteral(StringBuilder text)
    {
        if (text.Length > 0)
        {
            _parts.Add(new DateFieldPart(LiteralName, text.ToString()));
            text.Clear();
        }
    }

    private void AddField(char letter, int length)
    {
        switch (letter)
        {
            case 'd':
                AddNumber("day", DatePart.Day, LargestDay, _texts.DayHint);
                break;
            case 'M' when length >= ShortMonthLength:
                var monthNames = length >= FullMonthLength
                    ? _format.MonthNames
                    : _format.AbbreviatedMonthNames;
                AddMonthName(monthNames);
                break;
            case 'M':
                AddNumber("month", DatePart.Month, LargestMonth, _texts.MonthHint);
                break;
            case 'y':
                var hasLetters = _input.FieldKind is FieldKind.Date or FieldKind.LocalDateTime;
                var yearHint = hasLetters
                    ? _texts.YearHint
                    : YearHint;
                AddNumber("year", DatePart.Year, LargestYear, yearHint, YearHint.Length);
                break;
            case 'w':
                AddNumber("week", DatePart.Week, LargestWeek, ShortHint);
                break;
            case 'H':
                AddNumber("hour", DatePart.Hour, LargestHour, ShortHint);
                break;
            case 'h':
                AddNumber("hour", DatePart.HourOfHalf, Noon, ShortHint);
                break;
            case 'm':
                AddNumber("minute", DatePart.Minute, LargestSixtieth, ShortHint);
                break;
            case 's':
                AddNumber("second", DatePart.Second, LargestSixtieth, ShortHint);
                if (_input.CountsMilliseconds)
                {
                    _parts.Add(new DateFieldPart(LiteralName, _texts.Culture.NumberFormat.NumberDecimalSeparator));
                    AddNumber("millisecond", DatePart.Millisecond, LargestMillisecond, MillisecondHint, MillisecondHint.Length);
                }

                break;
            case 't':
                AddName("ampm", DatePart.DayHalf, _date.Find(DatePart.DayHalf), [_format.AMDesignator, _format.PMDesignator]);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(letter), letter, "The letter is not defined.");
        }
    }

    private void AddNumber(string name, DatePart unit, int maximum, string hint, int digitCount = UsualDigitCount)
    {
        var format = "D" + digitCount.ToString(CultureInfo.InvariantCulture);
        var text = _date.Find(unit)?.ToString(format, CultureInfo.InvariantCulture) ?? hint;
        AddField(name, text, unit, maximum, digitCount, [], [hint, maximum.ToString(format, CultureInfo.InvariantCulture)]);
    }

    private void AddMonthName(string[] names)
    {
        // Some calendars have 13 months, so the last name can be empty.
        ImmutableArray<string> months = [.. names.Take(LargestMonth)];
        var index = _date.Find(DatePart.Month) is { } month and > 0
            ? month - 1
            : default(int?);
        AddName("month", DatePart.Month, index, months);
    }

    private void AddName(string name, DatePart unit, int? index, ImmutableArray<string> names)
    {
        const char HintCharacter = '-';
        var hint = new string(HintCharacter, names.Max(static item => item.Length));
        var text = index is { } number
            ? names[number]
            : hint;
        AddField(name, text, unit, names.Length, 0, names, names.Add(hint));
    }

    private void AddField(string name, string text, DatePart unit, int maximum, int digitCount, ImmutableArray<string> names, ImmutableArray<string> alternatives)
    {
        _parts.Add(new DateFieldPart($"-webkit-datetime-edit-{name}-field", text, unit, maximum, digitCount, names, alternatives));
    }
}
