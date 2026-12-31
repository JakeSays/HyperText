using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Small documents whose colors are those in Chrome. Each line contains a document, the colors for
// the letters, and the letters of 20 x 10 points, which are 10 pixels apart. "-" stands for white,
// and "." for a point at a soft edge.
public sealed class PictureTests
{
    private const int StepSize = 10;

    // Chrome and our painter round some colors in different directions.
    private const int Tolerance = 3;

    [Theory]
    [InlineData("BoxPictures.txt")]
    [InlineData("ClipPictures.txt")]
    [InlineData("DrawingPictures.txt")]
    [InlineData("FilterPictures.txt")]
    [InlineData("ImagePictures.txt")]
    [InlineData("ScrollbarPictures.txt", ScrollbarKind.Standard)]
    internal void ColorsAreThoseOfChrome(string file, ScrollbarKind scrollbars = ScrollbarKind.Hidden)
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", file)))
        {
            var fields = line.Split('\t');
            using var page = new DrawnPage(fields[0], scrollbars);
            if (FindDifference(page, fields[1].Split(' '), fields[2].Split('|')) is { } difference)
            {
                differences.Add($"{fields[0]}\n    {difference}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    private static string? FindDifference(DrawnPage page, string[] colorTexts, string[] rows)
    {
        const char White = '-';
        const char SoftEdge = '.';
        var colors = colorTexts.ToDictionary(static text => text[0], static text => "#" + text[1..]);
        colors.Add(White, "#ffffff");
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                var letter = rows[row][column];
                if (letter == SoftEdge)
                {
                    continue;
                }

                var x = (column * StepSize) + (StepSize / 2);
                var y = (row * StepSize) + (StepSize / 2);
                var color = page.FindColor(x, y);
                if (!AreSimilar(colors[letter], color))
                {
                    return $"{x},{y}: Chrome {colors[letter]}, actual {color}";
                }
            }
        }

        return null;
    }

    private static bool AreSimilar(string first, string second)
    {
        const int DigitCount = 2;
        for (var i = 1; i < first.Length; i += DigitCount)
        {
            var firstLevel = int.Parse(first.AsSpan(i, DigitCount), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var secondLevel = int.Parse(second.AsSpan(i, DigitCount), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (Math.Abs(firstLevel - secondLevel) > Tolerance)
            {
                return false;
            }
        }

        return true;
    }
}
