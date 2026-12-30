using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HyperText.Style.Tests;

public sealed class ComputedValueTests
{
    // The documents with this mark lack a doctype.
    private const string QuirksMark = "<!quirks>";

    // Each line contains the names of properties, a document, and the values that Chrome 159 computes for the element "t" in a
    // window of 800 x 600 pixels.
    [Theory]
    [InlineData("ComputedValues.txt")]
    [InlineData("MathValues.txt")]
    [InlineData("ShapeValues.txt")]
    public void ComputesValuesLikeChrome(string file)
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", file)))
        {
            if (line.StartsWith('#'))
            {
                continue;
            }

            var fields = line.Split('\t');
            var html = fields[1].StartsWith(QuirksMark, StringComparison.Ordinal)
                ? fields[1][QuirksMark.Length..]
                : "<!DOCTYPE html>" + fields[1];
            using var document = new StyledDocument(html);
            var actual = string.Join('\t', fields[0].Split(',').Select(property => document.GetValue("t", property)));
            var expected = string.Join('\t', fields[2..]).Replace("empty.html", "page.html", StringComparison.Ordinal);
            if (actual != expected)
            {
                differences.Add($"{fields[1]} | {expected} | {actual}");
            }
        }

        Assert.Empty(differences);
    }

    // The window has 800 x 600 pixels, and the font of the element 20.
    [Theory]
    [InlineData("50vw", "400px")]
    [InlineData("50vh", "300px")]
    [InlineData("calc(1vw + 1vh + 1vmin + 1vmax)", "28px")]
    [InlineData("calc(1svw + 1lvh + 1dvmin)", "20px")]
    [InlineData("min(30px, 1em, 5vw)", "20px")]
    [InlineData("max(30px, 1em, 5vw)", "40px")]
    [InlineData("clamp(1em, 1vh, 5vw)", "20px")]
    [InlineData("calc(100vw - 100vh)", "200px")]
    public void LengthsDependOnWindow(string value, string expected)
    {
        using var document = new StyledDocument($"<!DOCTYPE html><p id=t style='font-size: 20px; width: {value}'>");
        Assert.Equal(expected, document.GetValue("t", "width"));
    }
}
