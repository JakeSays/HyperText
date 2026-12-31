using System;
using System.Collections.Generic;
using System.IO;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Editing.Tests.Standard;

// The standard tests for editing, as far as our editor intentionally has the same results. The
// names of the commands are those of "document.execCommand".
public sealed class StandardEditingTests
{
    // Each line of the file consists of the message, the expected message, and pairs of a command
    // and its value. Symbols stand for line breaks and tabs.
    private const int FirstCommandIndex = 2;

    private const char LineBreakSymbol = '\u240A';
    private const char TabSymbol = '\u2409';

    [Fact]
    public void ResultsAreThoseOfTheStandard()
    {
        const int MaximumReportCount = 5;
        var reports = new List<string>();
        var count = 0;
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "StandardEditing.txt")))
        {
            if (line.StartsWith('#'))
            {
                continue;
            }

            count++;
            var fields = Array.ConvertAll(line.Split('\t'), static field => field.Replace(LineBreakSymbol, '\n').Replace(TabSymbol, '\t'));
            if (Run(fields) is { } report)
            {
                reports.Add($"{line}: {report}");
            }
        }

        Assert.NotEqual(0, count);
        Assert.True(reports.Count == 0, $"{reports.Count} results are different.\n{string.Join('\n', reports.GetRange(0, int.Min(reports.Count, MaximumReportCount)))}");
    }

    // The result is null if everything is right.
    private static string? Run(string[] fields)
    {
        using var message = new MarkedMessage(fields[0]);
        using var expectedMessage = new MarkedMessage(fields[1]);
        var before = message.Body.InnerHtml;
        for (var i = FirstCommandIndex; i < fields.Length; i += 2)
        {
            message.Editor.Execute(StandardCommands.Find(fields[i], fields[i + 1])!);
        }

        var after = message.Body.InnerHtml;
        if (message.Compare(expectedMessage, out var report) is not MessageDifference.None)
        {
            return $"{after}: {report}";
        }

        while (message.Editor.History.CanUndo)
        {
            message.Editor.History.Undo();
        }

        return message.Body.InnerHtml == before
            ? null
            : $"Undo resulted in {message.Body.InnerHtml}.";
    }
}
