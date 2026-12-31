using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class Html5LibTokenizerTests
{
    // The files are complete copies, so a smaller number means that cases got lost.
    private const int CaseCount = 6808;

    private static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "TestData");

    private static readonly string TokenizerDirectory = Path.Combine(DataDirectory, "Html5Lib", "Tokenizer");

    // The cases where shipping Chromium does something else. The descriptions in the file state the
    // reasons.
    private static readonly Dictionary<string, string> Differences = TokenizerTestFile
        .Read(Path.Combine(DataDirectory, "ChromiumTokenizerDifferences.test"))
        .ToDictionary(testCase => testCase.Key, testCase => testCase.Expected);

    public static TheoryData<string> Files =>
    [
        .. Directory.GetFiles(TokenizerDirectory).Select(path => Path.GetFileName(path)).Order(StringComparer.Ordinal),
    ];

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryCaseProducesTheExpectedTokens(string file)
    {
        var failures = new List<string>();
        foreach (var testCase in TokenizerTestFile.Read(Path.Combine(TokenizerDirectory, file)))
        {
            var expected = Differences.GetValueOrDefault(testCase.Key, testCase.Expected);
            var actual = testCase.Run();
            if (actual != expected)
            {
                failures.Add($"{testCase.Key}\n  expected {expected}\n  actual   {actual}");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} failures\n{string.Join('\n', failures)}");
    }

    [Fact]
    public void EveryDifferenceBelongsToACase()
    {
        var cases = Directory.GetFiles(TokenizerDirectory)
            .SelectMany(path => TokenizerTestFile.Read(path))
            .ToList();
        Assert.True(cases.Count >= CaseCount, $"Only {cases.Count} cases were found.");
        foreach (var (key, expected) in Differences)
        {
            Assert.Contains(cases, testCase => testCase.Key == key && testCase.Expected != expected);
        }
    }
}
