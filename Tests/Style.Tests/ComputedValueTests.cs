using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Std.Html.Style.Tests;

public sealed class ComputedValueTests
{
    // The documents with this mark lack a doctype.
    private const string QuirksMark = "<!quirks>";

    // Each line contains the names of properties, a document, and the values that Chrome 159 computes for the element "t" in a
    // window of 800 x 600 pixels.
    [Fact]
    public void ComputesValuesLikeChrome()
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "ComputedValues.txt")))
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
}
