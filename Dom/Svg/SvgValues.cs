using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

// Reads and creates the values of attributes that do not have a type of their own. A single error
// makes the whole text invalid, and the result is null then.
internal static class SvgValues
{
    private const int PercentsPerUnit = 100;

    public static double? ParseNumber(string text)
    {
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        if (!reader.ReadNumber(out var number))
        {
            return null;
        }

        reader.SkipSpaces();
        return reader.IsAtEnd
            ? number
            : null;
    }

    // A number, or the same as a percentage.
    public static double? ParseProportion(string text)
    {
        return SvgLength.Parse(text) switch
        {
            { Unit: LengthUnit.None } length => length.Number,
            { Unit: LengthUnit.Percentage } length => length.Number / PercentsPerUnit,
            _ => null,
        };
    }

    public static int? ParseInteger(string text)
    {
        return int.TryParse(AsciiWhiteSpace.Trim(text), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    public static ImmutableArray<double>? ParseNumbers(string text)
    {
        return ParseList<double>(text, (ref reader, out number) => reader.ReadNumber(out number));
    }

    public static ImmutableArray<SvgLength>? ParseLengths(string text)
    {
        return ParseList<SvgLength>(text, SvgLength.Read);
    }

    // If the last point is not complete, all others still count.
    public static ImmutableArray<DomPoint>? ParsePoints(string text)
    {
        var points = ImmutableArray.CreateBuilder<DomPoint>();
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        while (!reader.IsAtEnd)
        {
            if (!reader.ReadNumber(out var x))
            {
                return null;
            }

            reader.SkipSeparator();
            if (reader.IsAtEnd)
            {
                break;
            }

            if (!reader.ReadNumber(out var y))
            {
                return null;
            }

            points.Add(new DomPoint(x, y));
            reader.SkipSeparator();
        }

        return points.DrainToImmutable();
    }

    // A space as the separator also stands for other white space. Between two commas, a word can be
    // empty.
    public static ImmutableArray<string> ParseWords(string text, char separator)
    {
        return separator is ' '
            ? [.. AsciiWhiteSpace.Collapse(text).Split(' ', StringSplitOptions.RemoveEmptyEntries)]
            : [.. text.Split(separator).Select(AsciiWhiteSpace.Trim)];
    }

    // The width and the height of a view box must not be negative. In contrast to a list, it cannot
    // end with a comma.
    public static DomRectangle? ParseRectangle(string text)
    {
        return !AsciiWhiteSpace.Trim(text).EndsWith(',') && ParseNumbers(text) is [var x, var y, >= 0 and var width, >= 0 and var height]
            ? new DomRectangle(x, y, width, height)
            : null;
    }

    // The default value of the array type counts as an empty list.
    public static string Join<TValue>(ImmutableArray<TValue> values, string separator = " ")
    {
        if (values.IsDefault)
        {
            return "";
        }

        return string.Join(separator, values.Select(value => value is double number
            ? NumberRules.Format(number)
            : value!.ToString()));
    }

    public static double RequireFinite(double number)
    {
        return double.IsFinite(number)
            ? number
            : throw new ArgumentOutOfRangeException(nameof(number), number, "The number must be finite.");
    }

    // There can be a separator after the last value, as in browsers.
    private static ImmutableArray<TValue>? ParseList<TValue>(string text, SvgValueReader<TValue> readValue)
    {
        var values = ImmutableArray.CreateBuilder<TValue>();
        var reader = new SvgReader(text);
        reader.SkipSpaces();
        while (!reader.IsAtEnd)
        {
            if (!readValue(ref reader, out var value))
            {
                return null;
            }

            values.Add(value);

            // Two numbers such as 1-2 do not need anything between them.
            reader.SkipSeparator();
        }

        return values.DrainToImmutable();
    }
}
