// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Dom.Forms;

namespace HyperText.Dom.Elements;

// Dates and times that the user fills out part by part
public sealed partial class InputElement
{
    // What the user has entered since the last change by the document, or null. The value is empty
    // as long as something is missing.
    private DateParts? _dateParts;

    internal DateParts DateParts => _dateParts ?? DateParts.Parse(FieldKind, Value, CountsSeconds, CountsMilliseconds);

    // The first and the last day that the attributes "min" and "max" allow, or null
    internal DateTime? FirstDay => FindDay(HtmlAttribute.Min);

    internal DateTime? LastDay => FindDay(HtmlAttribute.Max);

    // The result is false if the value stays the same.
    internal bool ChangeDateByUser(DateParts parts)
    {
        var previousValue = Value;
        ChangeValueByUser(Sanitize(parts.Format()));
        _dateParts = parts;
        HasBadInput = Value is "" && !parts.IsEmpty;
        return Value != previousValue;
    }

    // Reduces the range of a part if the attributes "min" and "max" only allow some of its numbers.
    // For example, this happens to the month if both are in the same year.
    internal void LimitPart(DatePart part, ref int minimum, ref int maximum)
    {
        if (part is DatePart.DayHalf or DatePart.HourOfHalf)
        {
            return;
        }

        var lowest = ParseLimit(HtmlAttribute.Min);
        var highest = ParseLimit(HtmlAttribute.Max);
        for (var larger = DatePart.Year; larger < part; larger++)
        {
            if (larger is not DatePart.DayHalf and not DatePart.HourOfHalf && HasPart(larger) && (lowest is null || highest is null || lowest.Find(larger) != highest.Find(larger)))
            {
                return;
            }
        }

        var first = int.Max(minimum, lowest?.Find(part) ?? minimum);
        var last = int.Min(maximum, highest?.Find(part) ?? maximum);

        // A range of times can include midnight.
        if (first <= last)
        {
            minimum = first;
            maximum = last;
        }
    }

    // How far the arrow keys change a part of a time. A field with steps of 15 minutes only offers
    // four different minutes. The steps start at the base.
    internal int FindPartStep(DatePart part, out int stepBase)
    {
        const int HoursPerHalf = 12;
        long unit;
        long size;
        stepBase = 0;
        switch (part)
        {
            case DatePart.Hour:
                unit = DateRules.MillisecondsPerHour;
                size = DateRules.MillisecondsPerDay;
                break;
            case DatePart.HourOfHalf:
                unit = DateRules.MillisecondsPerHour;
                size = DateRules.MillisecondsPerHour * HoursPerHalf;
                break;
            case DatePart.Minute:
                unit = DateRules.MillisecondsPerMinute;
                size = DateRules.MillisecondsPerHour;
                break;
            case DatePart.Second:
                unit = DateRules.MillisecondsPerSecond;
                size = DateRules.MillisecondsPerMinute;
                break;
            case DatePart.Millisecond:
                unit = 1;
                size = DateRules.MillisecondsPerSecond;
                break;
            case DatePart.Year or DatePart.Month or DatePart.Week or DatePart.Day or DatePart.DayHalf:
                return 1;
            default:
                throw new ArgumentOutOfRangeException(nameof(part), part, "The part is not defined.");
        }

        if (GetStep(FieldKind) is not { } step)
        {
            return 1;
        }

        step = step % size == 0
            ? size
            : step;
        if (size % step != 0 || step % unit != 0)
        {
            return 1;
        }

        var start = GetLimit(HtmlAttribute.Min) ?? GetLimit(HtmlAttribute.Value) ?? 0;
        stepBase = (int)(double.Floor(start / unit) % (size / unit));
        return (int)(step / unit);
    }

    // The value that the field gets for a moment, for example the week that contains it
    internal string FormatMoment(DateTime moment)
    {
        var time = (long)double.Floor((moment - DateTime.UnixEpoch).TotalMilliseconds);
        var number = FieldKind is FieldKind.Month
            ? DateRules.GetMonth(time)
            : time;
        return FieldRules.ConvertToText(FieldKind, number);
    }

    // The moment that a value stands for. The result is null for an empty value, and for years that
    // .NET does not know.
    internal DateTime? FindMoment(string value)
    {
        if (FieldRules.ConvertToNumber(FieldKind, value) is not { } number)
        {
            return null;
        }

        var time = FieldKind is FieldKind.Month
            ? DateRules.GetStartOfMonth((long)number)
            : number;
        return time <= (DateTime.MaxValue - DateTime.UnixEpoch).TotalMilliseconds
            ? DateTime.UnixEpoch.AddMilliseconds(time)
            : null;
    }

    // Whether the user can choose this day, or the week or month that contains it. A day is
    // possible if the field allows at least one of its times.
    internal bool AllowsDay(DateTime day)
    {
        var start = FindNumber(day, true);
        var end = FindNumber(day, false);
        return CreateStepRange().FindAllowed(start, true) <= end;
    }

    // The closest day that the user can choose, beginning with the given one. The result is null if
    // all other days are excluded.
    internal DateTime? FindAllowedDay(DateTime day, bool isForward)
    {
        if (AllowsDay(day))
        {
            return day.Date;
        }

        return CreateStepRange().FindAllowed(FindNumber(day, isForward), isForward) is { } number
            ? FindMoment(FieldRules.ConvertToText(FieldKind, number))?.Date
            : null;
    }

    // The number that stands for a day in fields of this type. In a field with a time, a day has
    // several of them.
    private double FindNumber(DateTime day, bool isStart)
    {
        if (FieldKind is not FieldKind.LocalDateTime)
        {
            return FieldRules.ConvertToNumber(FieldKind, FormatMoment(day.Date)) ?? 0;
        }

        var time = (day.Date - DateTime.UnixEpoch).TotalMilliseconds;
        return isStart
            ? time
            : time + DateRules.MillisecondsPerDay - 1;
    }

    private DateTime? FindDay(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is { } text
            ? FindMoment(text)?.Date
            : null;
    }

    // Whether fields of this type contain the part.
    private bool HasPart(DatePart part)
    {
        return FieldKind switch
        {
            FieldKind.Date => part is DatePart.Year or DatePart.Month or DatePart.Day,
            FieldKind.Month => part is DatePart.Year or DatePart.Month,
            FieldKind.Week => part is DatePart.Year or DatePart.Week,
            FieldKind.Time => part >= DatePart.Hour,
            FieldKind.LocalDateTime => part is not DatePart.Week,
            FieldKind.Hidden or
            FieldKind.Text or
            FieldKind.Search or
            FieldKind.Telephone or
            FieldKind.Uri or
            FieldKind.MailAddress or
            FieldKind.Password or
            FieldKind.Number or
            FieldKind.Range or
            FieldKind.Color or
            FieldKind.CheckBox or
            FieldKind.RadioButton or
            FieldKind.File or
            FieldKind.Submit or
            FieldKind.Image or
            FieldKind.Reset or
            FieldKind.Button => false,
            _ => throw new InvalidOperationException("The kind of the field is not defined."),
        };
    }

    private DateParts? ParseLimit(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is { } text && FieldRules.Sanitize(FieldKind, text) is { Length: > 0 } value
            ? DateParts.Parse(FieldKind, value, true, true)
            : null;
    }
}
