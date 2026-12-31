using System;
using System.Globalization;
using HyperText.Dom;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Tables;

// The width of a table, a column or a cell, such as "50%" or "100px". Other values such as "auto"
// do not have a number.
internal readonly struct TableLength
{
    public const string WidthProperty = "width";

    private const char Percent = '%';
    private const string PercentUnit = "%";
    private const string PixelUnit = "px";

    public double Number { get; }

    // The unit is empty for pixels in an attribute.
    public string Unit { get; }

    public bool IsPercentage => Unit is PercentUnit;

    public bool IsPixels => Unit is PixelUnit or "";

    private TableLength(double number, string unit)
    {
        Number = number;
        Unit = unit;
    }

    public static TableLength CreatePixels(double number)
    {
        return new TableLength(number, PixelUnit);
    }

    public static TableLength CreatePercentage(double number)
    {
        return new TableLength(number, PercentUnit);
    }

    public static TableLength? FindInStyle(Element element)
    {
        return Parse(StyleText.Find(element, WidthProperty));
    }

    public static TableLength? FindInAttribute(Element element)
    {
        return Parse(element.GetAttribute(HtmlAttribute.Width));
    }

    // The style is more important than the attribute.
    public static TableLength? Find(Element element)
    {
        return FindInStyle(element) ?? FindInAttribute(element);
    }

    // Sets the width in the style of an element, or removes it from there.
    public static void SetInStyle(Element element, TableLength? length)
    {
        StyleText.Set(element, WidthProperty, length?.ToString());
    }

    // Attributes only allow whole pixels.
    public static void SetInAttribute(Element element, TableLength? length)
    {
        if (length is { } value)
        {
            var text = value.IsPixels
                ? double.Round(value.Number).ToString(CultureInfo.InvariantCulture)
                : value.ToString();
            element.SetAttribute(HtmlAttribute.Width, text);
        }
        else
        {
            element.RemoveAttribute(HtmlAttribute.Width);
        }
    }

    // Changes the number at each place where the element defines its width.
    public static void Change(Element element, Func<TableLength, double> findNumber)
    {
        if (FindInStyle(element) is { } style)
        {
            SetInStyle(element, new TableLength(findNumber(style), style.Unit));
        }

        if (FindInAttribute(element) is { } attribute)
        {
            SetInAttribute(element, new TableLength(findNumber(attribute), attribute.Unit));
        }
    }

    public TableLength Add(double number)
    {
        return new TableLength(Number + number, Unit);
    }

    public override string ToString()
    {
        const int Digits = 2;
        return double.Round(Number, Digits).ToString(CultureInfo.InvariantCulture) + Unit;
    }

    private static TableLength? Parse(string? text)
    {
        var value = (text ?? "").Trim();
        var end = value.Length;
        while (end > 0 && (char.IsAsciiLetter(value[end - 1]) || value[end - 1] == Percent))
        {
            end--;
        }

        return double.TryParse(value.AsSpan(0, end), NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && number >= 0
            ? new TableLength(number, value[end..].ToLowerInvariant())
            : null;
    }
}
