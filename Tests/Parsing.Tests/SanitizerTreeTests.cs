using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace HyperText.Parsing.Tests;

public sealed class SanitizerTreeTests
{
    // The files are complete copies, so a smaller number means that cases got lost.
    private const int CaseCount = 394;

    private static readonly string DataDirectory = Path.Combine(AppContext.BaseDirectory, "TestData");

    private static readonly string CaseDirectory = Path.Combine(DataDirectory, "Sanitizer");

    // The cases where shipping Chromium does something else. The descriptions in the file state the reasons.
    private static readonly List<SanitizerTestCase> Differences = SanitizerTestCase
        .ReadAll(Path.Combine(DataDirectory, "ChromiumSanitizerDifferences.dat"));

    private static readonly Dictionary<string, string> DifferentTrees = Differences
        .ToDictionary(testCase => testCase.GetKey(testCase.Method!), testCase => testCase.Expected);

    // Some cases contain the browser method. The method in the row is for all others.
    [Theory]
    [InlineData("AdoptionAgency.dat", "setHTML")]
    [InlineData("BasicFiltering.dat", "setHTML")]
    [InlineData("BasicFiltering.dat", "setHTMLUnsafe")]
    [InlineData("DocumentAll.dat", "parseHTML")]
    [InlineData("DocumentAll.dat", "parseHTMLUnsafe")]
    [InlineData("DocumentComplete.dat", "parseHTML")]
    [InlineData("DocumentComplete.dat", "parseHTMLUnsafe")]
    [InlineData("DocumentSafe.dat", "parseHTML")]
    [InlineData("DocumentUnsafe.dat", "parseHTMLUnsafe")]
    [InlineData("DuplicateBodyFragment.dat", "setHTML")]
    [InlineData("DuplicateBodySafe.dat", "parseHTML")]
    [InlineData("DuplicateBodyUnsafe.dat", "parseHTMLUnsafe")]
    [InlineData("EqualFormatting.dat", "setHTML")]
    [InlineData("InstructionsAll.dat", "setHTML")]
    [InlineData("InstructionsAll.dat", "setHTMLUnsafe")]
    [InlineData("InstructionsSafe.dat", "setHTML")]
    [InlineData("InstructionsUnsafe.dat", "setHTMLUnsafe")]
    [InlineData("MathMlAll.dat", "setHTML")]
    [InlineData("MathMlAll.dat", "setHTMLUnsafe")]
    [InlineData("MathMlSafe.dat", "setHTML")]
    [InlineData("MathMlUnsafe.dat", "setHTMLUnsafe")]
    [InlineData("Safety.dat", "setHTML")]
    [InlineData("ScriptTokenizer.dat", "setHTML")]
    [InlineData("TopLevelTemplate.dat", "setHTMLUnsafe")]
    [InlineData("TreeConstruction.dat", "setHTML")]
    [InlineData("Unsafety.dat", "setHTMLUnsafe")]
    public void EveryCaseProducesTheExpectedTree(string file, string method)
    {
        Check(file, method, testCase => testCase.Run(testCase.Method ?? method, testCase.Configuration));
    }

    [Theory]
    [InlineData("setHTML", "{}")]
    [InlineData("setHTML", "{ \"javascriptURLs\": false }")]
    [InlineData("setHTML", "{ \"javascriptURLs\": true }")]
    [InlineData("setHTMLUnsafe", "{ \"javascriptURLs\": false }")]
    public void ScriptAddressesDisappear(string method, string configuration)
    {
        Check("JavaScriptAddresses.dat", method, testCase => testCase.Run(method, configuration));
    }

    [Fact]
    public void EveryDifferenceBelongsToACase()
    {
        var cases = Directory.GetFiles(CaseDirectory)
            .SelectMany(path => SanitizerTestCase.ReadAll(path))
            .ToList();
        Assert.Equal(CaseCount, cases.Count);
        foreach (var difference in Differences)
        {
            var key = difference.GetKey(difference.Method!);
            Assert.Contains(cases, testCase => testCase.GetKey(difference.Method!) == key && testCase.Expected != difference.Expected);
        }
    }

    private static void Check(string file, string method, Func<SanitizerTestCase, string> run)
    {
        var failures = new List<string>();
        foreach (var testCase in SanitizerTestCase.ReadAll(Path.Combine(CaseDirectory, file)))
        {
            var key = testCase.GetKey(testCase.Method ?? method);
            var expected = DifferentTrees.GetValueOrDefault(key, testCase.Expected);
            var actual = run(testCase);
            if (actual != expected)
            {
                failures.Add($"case {key}\nexpected\n{expected}\nactual\n{actual}\n");
            }
        }

        Assert.True(failures.Count == 0, $"{failures.Count} failures\n{string.Join('\n', failures)}");
    }
}
