using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// The elements at certain points of a page
public sealed class HitTests
{
    private const int StepSize = 10;

    // Each line contains a document, and the identifiers of the elements at 20 x 10 points in
    // Chrome. The points are 10 pixels apart, and all identifiers are single letters.
    [Fact]
    public void ElementsAreThoseOfChrome()
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "Hits.txt")))
        {
            var fields = line.Split('\t');
            using var page = new DrawnPage(fields[0]);
            var rows = fields[1].Split('|');
            var actual = new List<string>();
            for (var i = 0; i < rows.Length; i++)
            {
                actual.Add(DescribeRow(page, i, rows[i].Length));
            }

            var text = string.Join('|', actual);
            if (text != fields[1])
            {
                differences.Add($"{fields[0]}\n    Chrome {fields[1]}\n    actual {text}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    private static string DescribeRow(DrawnPage page, int row, int count)
    {
        const char Nothing = '-';
        var letters = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            var point = new Vector2((i * StepSize) + (StepSize / 2), (row * StepSize) + (StepSize / 2));
            var identifier = PageHitTester.Find(page.Page, point).Element?.GetAttribute("id");
            var letter = string.IsNullOrEmpty(identifier)
                ? Nothing
                : identifier[0];
            letters.Append(letter);
        }

        return letters.ToString();
    }
}
