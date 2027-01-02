using System;
using System.IO;
using HyperText.Fuzzer.Styles;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class FuzzerToolTests : IDisposable
{
    private readonly ScratchDirectory _failures = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _errors = new();

    // A fixed range of cases, so that the result is the same in every run.
    [Theory]
    [InlineData("html")]
    [InlineData("css")]
    public void TheParserSurvivesChangedInput(string kind)
    {
        // The usual limit is too short for a Debug build on a busy computer.
        const string TimeLimit = "60";
        var exitCode = Run(_failures.Path, "--kind", kind, "--count", "3000", "--seconds", TimeLimit);
        Assert.True(exitCode is ExitCode.Success, _output.ToString());
        Assert.Contains("3000 cases, 0 failures", _output.ToString());
        Assert.Empty(Directory.GetFiles(_failures.Path));
    }

    // With a time limit of zero, every case fails.
    [Fact]
    public void AFailedMessageIsSaved()
    {
        var options = new FuzzerOptions(_failures.Path, [], HtmlFuzzer.Html, 5, 1, 1, TimeSpan.Zero);
        var session = new FuzzSession(options, _output);
        Assert.Equal(ExitCode.FailureFound, session.Run());
        var expected = new MessageCaseFactory(new SeedSource([])).Create(5);
        Assert.Equal(expected.Bytes, File.ReadAllBytes(Path.Combine(_failures.Path, "case-5.html")));
        Assert.Contains("time limit", File.ReadAllText(Path.Combine(_failures.Path, "case-5.txt")));
    }

    [Fact]
    public void AFailedStyleSheetIsSaved()
    {
        var options = new FuzzerOptions(_failures.Path, [], HtmlFuzzer.Css, 5, 1, 1, TimeSpan.Zero);
        var session = new FuzzSession(options, _output);
        Assert.Equal(ExitCode.FailureFound, session.Run());
        var expected = new StyleCaseFactory(new StyleSeedSource([])).Create(5);
        Assert.Equal(expected.Bytes, File.ReadAllBytes(Path.Combine(_failures.Path, "case-5.css")));
        Assert.Contains("time limit", File.ReadAllText(Path.Combine(_failures.Path, "case-5.txt")));
    }

    [Fact]
    public void ARunStopsAfterManyFailures()
    {
        var options = new FuzzerOptions(_failures.Path, [], HtmlFuzzer.Html, 1, 10_000, 2, TimeSpan.Zero);
        var session = new FuzzSession(options, _output);
        Assert.Equal(ExitCode.FailureFound, session.Run());

        // Each thread can finish one more case.
        Assert.InRange(Directory.GetFiles(_failures.Path, "*.html").Length, 20, 21);
    }

    [Fact]
    public void InvalidArgumentsShowTheUsage()
    {
        Assert.Equal(ExitCode.InvalidArguments, Run());
        Assert.Contains(HtmlFuzzer.Description.Usage, _errors.ToString());
        Assert.Contains("--kind <html|css>: what to change (html if not given)", HtmlFuzzer.Description.Usage);
    }

    [Fact]
    public void AMissingSeedDirectoryIsReported()
    {
        Assert.Equal(ExitCode.InvalidArguments, Run(_failures.Path, Path.Combine(_failures.Path, "missing")));
        Assert.Contains("missing", _errors.ToString());
    }

    public void Dispose()
    {
        _failures.Dispose();
    }

    private ExitCode Run(params string[] arguments)
    {
        return new FuzzerTool(_output, _errors, HtmlFuzzer.Description).Run(arguments);
    }
}
