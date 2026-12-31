using System;
using System.Collections.Generic;
using System.IO;

namespace HyperText.Css.Tests;

// Reads files with one test case in each line. Tabs separate the fields, and "#" starts a comment
// at the top of the file.
internal static class CaseFile
{
    public static List<string[]> Read(string name)
    {
        var cases = new List<string[]>();
        var isAtTop = true;
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", name)))
        {
            isAtTop = isAtTop && line.StartsWith('#');
            if (!isAtTop)
            {
                cases.Add(line.Split('\t'));
            }
        }

        return cases;
    }
}
