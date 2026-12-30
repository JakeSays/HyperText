using System;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class FuzzerOptionsTests
{
    [Fact]
    public void OnlyTheFailureDirectoryIsRequired()
    {
        Assert.True(FuzzerOptions.Parse(["failures"], out var options, out var problem));
        Assert.Null(problem);
        Assert.Equal("failures", options.FailureDirectory);
        Assert.Empty(options.SeedDirectories);
        Assert.Equal(InputKind.Html, options.Kind);
        Assert.Equal(1, options.FirstNumber);
        Assert.InRange(options.ThreadCount, 1, Environment.ProcessorCount);
    }

    [Fact]
    public void OptionsCanBeAnywhere()
    {
        string[] arguments = ["--first", "7", "failures", "--count", "8", "mail", "--threads", "3", "more", "--seconds", "5", "--kind", "css"];
        Assert.True(FuzzerOptions.Parse(arguments, out var options, out _));
        Assert.Equal("failures", options.FailureDirectory);
        Assert.Equal(["mail", "more"], options.SeedDirectories);
        Assert.Equal(InputKind.Css, options.Kind);
        Assert.Equal(7, options.FirstNumber);
        Assert.Equal(8, options.CaseCount);
        Assert.Equal(3, options.ThreadCount);
        Assert.Equal(TimeSpan.FromSeconds(5), options.TimeLimit);
    }

    [Theory]
    [InlineData()]
    [InlineData("--count", "5")]
    [InlineData("failures", "--count")]
    [InlineData("failures", "--count", "0")]
    [InlineData("failures", "--count", "-5")]
    [InlineData("failures", "--count", "x")]
    [InlineData("failures", "--count", "2000000000")]
    [InlineData("failures", "--threads", "1000")]
    [InlineData("failures", "--kind", "xml")]
    [InlineData("failures", "--unknown", "5")]
    public void InvalidArgumentsAreReported(params string[] arguments)
    {
        Assert.False(FuzzerOptions.Parse(arguments, out var options, out var problem));
        Assert.Null(options);
        Assert.NotEqual("", problem);
    }
}
