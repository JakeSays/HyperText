using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Pages;

// Finds the link at a point of an image with the attribute "usemap", as the HTML standard describes it.
internal static class ImageMaps
{
    private const string Separators = " \t\n\f\r,;";
    private const string NumberStart = "0123456789.-+";

    // The element with the links of an image, or null
    public static MapElement? FindMap(ImageElement image)
    {
        const char NameMark = '#';
        var address = image.GetAttribute(HtmlAttribute.Usemap);
        var nameStart = address?.IndexOf(NameMark) ?? -1;
        return nameStart < 0
            ? null
            : FindMap(image.Document, address![(nameStart + 1)..]);
    }

    // The point is relative to the corner of the box, in CSS pixels.
    public static AreaElement? FindArea(ImageElement image, Vector2 point)
    {
        if (FindMap(image) is not { } map)
        {
            return null;
        }

        AreaElement? defaultArea = null;
        foreach (var node in map.Descendants)
        {
            if (node is not AreaElement area)
            {
                continue;
            }

            // The rest of the image belongs to this area.
            if (defaultArea is null && HasShape(area, "default"))
            {
                defaultArea = area;
            }
            else if (IsInside(area, point))
            {
                return area;
            }
        }

        return defaultArea;
    }

    // The shape of a link on the page, or null if its coordinates are not valid. The box is that of the image with its border.
    public static PaintPath? CreatePath(AreaElement area, PhysicalRect box, float zoom)
    {
        var rect = PaintRect.FromExactRect(box);
        if (HasShape(area, "default"))
        {
            return PaintPath.CreateRectangle(rect);
        }

        return CreatePath(area)?.Transform(Matrix3x2.CreateScale(zoom) * Matrix3x2.CreateTranslation(rect.TopLeft));
    }

    private static MapElement? FindMap(Document document, string name)
    {
        if (name.Length == 0)
        {
            return null;
        }

        foreach (var node in document.Descendants)
        {
            if (node is MapElement map && map.NameAttribute == name)
            {
                return map;
            }
        }

        return null;
    }

    private static bool HasShape(AreaElement area, string shape)
    {
        return area.Shape.Equals(shape, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsInside(AreaElement area, Vector2 point)
    {
        return HasShape(area, "default") || (CreatePath(area) is { } path && SkiaPaths.Contains(path, point));
    }

    // The shape in CSS pixels from the corner of the image, or null if there are not enough numbers.
    private static PaintPath? CreatePath(AreaElement area)
    {
        const int CircleLength = 3;
        const int RectangleLength = 4;
        const int MinimumPolygonLength = 6;
        var numbers = ParseNumbers(area.Coordinates);
        if (HasShape(area, "circle") || HasShape(area, "circ"))
        {
            return numbers.Count >= CircleLength && numbers[2] > 0
                ? PaintPath.CreateEllipse(new PaintRect(numbers[0], numbers[1], numbers[0], numbers[1]).Expand(numbers[2]))
                : null;
        }

        if (HasShape(area, "poly") || HasShape(area, "polygon"))
        {
            return numbers.Count >= MinimumPolygonLength
                ? CreatePolygon(numbers)
                : null;
        }

        // Every other word stands for a rectangle. Its corners can have any order.
        return numbers.Count >= RectangleLength
            ? PaintPath.CreateRectangle(new PaintRect(
                float.Min(numbers[0], numbers[2]),
                float.Min(numbers[1], numbers[3]),
                float.Max(numbers[0], numbers[2]),
                float.Max(numbers[1], numbers[3])))
            : null;
    }

    private static PaintPath CreatePolygon(List<float> numbers)
    {
        var points = new Vector2[numbers.Count / 2];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new Vector2(numbers[i * 2], numbers[(i * 2) + 1]);
        }

        return PaintPath.CreateLines(points, true).WithRule(true);
    }

    // Letters before a number do not matter, and a part that lacks a number counts as zero.
    private static List<float> ParseNumbers(string text)
    {
        var numbers = new List<float>();
        foreach (var range in text.AsSpan().SplitAny(Separators))
        {
            var part = text.AsSpan()[range];
            if (part.IsEmpty)
            {
                continue;
            }

            var start = part.IndexOfAny(NumberStart);
            var number = start < 0
                ? 0
                : NumberRules.ParseNumber(part[start..].ToString()) ?? 0;
            numbers.Add((float)number);
        }

        return numbers;
    }
}
