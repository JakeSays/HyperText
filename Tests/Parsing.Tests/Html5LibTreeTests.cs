using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class Html5LibTreeTests
{
    // The files are complete copies, so a smaller number means that cases got lost.
    private const int CaseCount = 1973;

    // The cases for a parser whose scripting flag is on.
    private const int ScriptingCaseCount = 14;

    // The scripts in these files change the tree. JavaScript is not supported, so the results
    // cannot be the same.
    private const string ScriptFilePattern = "scripted_";

    private static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "TestData");

    private static readonly string TreeDirectory = Path.Combine(DataDirectory, "Html5Lib", "TreeConstruction");

    // The cases where shipping Chromium does something else. The descriptions in the file state the
    // reasons.
    private static readonly Dictionary<string, string> Differences = TreeTestFile
        .Read(Path.Combine(DataDirectory, "ChromiumTreeDifferences.dat"))
        .ToDictionary(testCase => testCase.Key, testCase => testCase.Expected);

    public static TheoryData<string> Files =>
    [
        .. Directory.GetFiles(TreeDirectory)
            .Select(path => Path.GetFileName(path))
            .Where(file => !file.StartsWith(ScriptFilePattern, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal),
    ];

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryCaseProducesTheExpectedTree(string file)
    {
        var failures = new List<string>();
        foreach (var testCase in TreeTestFile.Read(Path.Combine(TreeDirectory, file)))
        {
            var expected = Differences.GetValueOrDefault(testCase.Key, testCase.Expected);
            var actual = testCase.Run();
            if (actual != expected)
            {
                failures.Add($"case {testCase.Key}\nexpected\n{expected}\nactual\n{actual}\n");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} failures\n{string.Join('\n', failures)}");
    }

    [Fact]
    public void EveryDifferenceBelongsToACase()
    {
        var cases = Directory.GetFiles(TreeDirectory)
            .SelectMany(path => TreeTestFile.Read(path))
            .ToList();
        Assert.Equal(CaseCount, cases.Count);
        Assert.Equal(ScriptingCaseCount, cases.Count(testCase => testCase.RequiresScripting));
        foreach (var (key, expected) in Differences)
        {
            Assert.Contains(cases, testCase => testCase.Key == key && testCase.Expected != expected);
        }
    }
}
