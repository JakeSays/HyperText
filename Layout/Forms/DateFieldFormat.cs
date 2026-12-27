// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Forms;

namespace Std.Html.Layout.Forms;

// Divides the text of a field for a date or a time into its parts, in the order that is usual in the language of the user. A
// part without a value displays a hint such as "mm".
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

    private readonly ImmutableArray<DateFieldPart>.Builder _parts = ImmutableArray.CreateBuilder<DateFieldPart>();
    private readonly InputElement _input;
    private readonly FieldTexts _texts;
    private readonly DateTimeFormatInfo _format;

    // The numbers in the value. The list is empty if the user has not chosen a date yet.
    private readonly ImmutableArray<int> _numbers;

    private DateFieldFormat(InputElement input, FieldTexts texts)
    {
        _input = input;
        _texts = texts;
        _format = texts.Culture.DateTimeFormat;
        _numbers = ParseNumbers(input.Value);
    }

    public static ImmutableArray<DateFieldPart> CreateParts(InputElement input, FieldTexts texts)
    {
        var format = new DateFieldFormat(input, texts);
        format.AddParts(format.FindPattern());
        return format._parts.DrainToImmutable();
    }

    private static ImmutableArray<int> ParseNumbers(string value)
    {
        var numbers = ImmutableArray.CreateBuilder<int>();
        var digits = new StringBuilder();
        foreach (var character in value + " ")
        {
            if (char.IsAsciiDigit(character))
            {
                digits.Append(character);
            }
            else if (digits.Length > 0)
            {
                numbers.Add(int.Parse(digits.ToString(), CultureInfo.InvariantCulture));
                digits.Clear();
            }
        }

        return numbers.DrainToImmutable();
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
            FieldKind.LocalDateTime => $"{_format.ShortDatePattern}, {timePattern}",
            _ => throw new InvalidOperationException($"The field '{_input.FieldKind}' does not contain a date."),
        };
    }

    // The value of a date consists of the year, the month, the day, and the time. Other fields have only some of them.
    private int? FindNumber(int datePosition, int timePosition)
    {
        var index = _input.FieldKind switch
        {
            FieldKind.Time => timePosition,
            FieldKind.LocalDateTime when timePosition >= 0 => timePosition + 3,
            _ => datePosition,
        };
        if (_numbers.IsEmpty || index < 0)
        {
            return null;
        }

        // Seconds are optional.
        return index < _numbers.Length
            ? _numbers[index]
            : 0;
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
            _parts.Add(new DateFieldPart(LiteralName, text.ToString(), []));
            text.Clear();
        }
    }

    private void AddField(char letter, int length)
    {
        switch (letter)
        {
            case 'd':
                AddNumber("day", FindNumber(2, -1), LargestDay, _texts.DayHint);
                break;
            case 'M' when length >= ShortMonthLength:
                AddMonthName(length >= FullMonthLength ? _format.MonthNames : _format.AbbreviatedMonthNames);
                break;
            case 'M':
                AddNumber("month", FindNumber(1, -1), LargestMonth, _texts.MonthHint);
                break;
            case 'y':
                var hasLetters = _input.FieldKind is FieldKind.Date or FieldKind.LocalDateTime;
                AddNumber("year", FindNumber(0, -1), LargestYear, hasLetters ? _texts.YearHint : YearHint, YearHint.Length);
                break;
            case 'w':
                AddNumber("week", FindNumber(1, -1), LargestWeek, ShortHint);
                break;
            case 'H':
                AddNumber("hour", FindNumber(-1, 0), LargestHour, ShortHint);
                break;
            case 'h':
                var hour = FindNumber(-1, 0) is { } number
                    ? ((number + Noon - 1) % Noon) + 1
                    : (int?)null;
                AddNumber("hour", hour, Noon, ShortHint);
                break;
            case 'm':
                AddNumber("minute", FindNumber(-1, 1), LargestSixtieth, ShortHint);
                break;
            case 's':
                AddNumber("second", FindNumber(-1, 2), LargestSixtieth, ShortHint);
                if (_input.CountsMilliseconds)
                {
                    _parts.Add(new DateFieldPart(LiteralName, _texts.Culture.NumberFormat.NumberDecimalSeparator, []));
                    AddNumber("millisecond", FindNumber(-1, 3), LargestMillisecond, MillisecondHint, MillisecondHint.Length);
                }

                break;
            case 't':
                AddDayHalf();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(letter), letter, "The letter is not defined.");
        }
    }

    private void AddNumber(string name, int? number, int maximum, string hint, int digitCount = 2)
    {
        var format = "D" + digitCount.ToString(CultureInfo.InvariantCulture);
        var text = number?.ToString(format, CultureInfo.InvariantCulture) ?? hint;
        _parts.Add(CreateField(name, text, [hint, maximum.ToString(format, CultureInfo.InvariantCulture)]));
    }

    private void AddMonthName(string[] names)
    {
        ImmutableArray<string> alternatives = [.. names.Where(static name => name.Length > 0)];
        var text = FindNumber(1, -1) is { } month and > 0
            ? alternatives[month - 1]
            : null;
        AddName("month", text, alternatives);
    }

    private void AddDayHalf()
    {
        var text = FindNumber(-1, 0) switch
        {
            null => null,
            < Noon => _format.AMDesignator,
            _ => _format.PMDesignator,
        };
        AddName("ampm", text, [_format.AMDesignator, _format.PMDesignator]);
    }

    private void AddName(string name, string? text, ImmutableArray<string> alternatives)
    {
        const char HintCharacter = '-';
        var hint = new string(HintCharacter, alternatives.Max(static item => item.Length));
        _parts.Add(CreateField(name, text ?? hint, alternatives.Add(hint)));
    }

    private static DateFieldPart CreateField(string name, string text, ImmutableArray<string> alternatives)
    {
        return new DateFieldPart($"-webkit-datetime-edit-{name}-field", text, alternatives);
    }
}
