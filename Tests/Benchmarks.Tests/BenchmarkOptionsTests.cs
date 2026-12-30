using System;
using Xunit;

namespace HyperText.Benchmarks.Tests;

public sealed class BenchmarkOptionsTests
{
    [Fact]
    public void OnlyADirectoryIsRequired()
    {
        Assert.True(BenchmarkOptions.Parse(["mail"], out var options, out var problem));
        Assert.Null(problem);
        Assert.Equal(["mail"], options.Directories);
        Assert.Equal(2_000, options.FileCount);
        Assert.Equal(TimeSpan.FromSeconds(1), options.Duration);
        Assert.Equal(BenchmarkKind.Trees, options.Kind);
    }

    [Theory]
    [InlineData("trees", BenchmarkKind.Trees)]
    [InlineData("pages", BenchmarkKind.Pages)]
    [InlineData("typing", BenchmarkKind.Typing)]
    internal void KindDecidesWhatToMeasure(string text, BenchmarkKind expected)
    {
        Assert.True(BenchmarkOptions.Parse(["mail", "--kind", text], out var options, out _));
        Assert.Equal(expected, options.Kind);
    }

    [Fact]
    public void OptionsCanBeAnywhere()
    {
        string[] arguments = ["--count", "8", "mail", "--seconds", "5", "more"];
        Assert.True(BenchmarkOptions.Parse(arguments, out var options, out _));
        Assert.Equal(["mail", "more"], options.Directories);
        Assert.Equal(8, options.FileCount);
        Assert.Equal(TimeSpan.FromSeconds(5), options.Duration);
    }

    [Theory]
    [InlineData()]
    [InlineData("--count", "5")]
    [InlineData("mail", "--count")]
    [InlineData("mail", "--count", "0")]
    [InlineData("mail", "--count", "x")]
    [InlineData("mail", "--seconds", "-1")]
    [InlineData("mail", "--kind", "x")]
    [InlineData("mail", "--unknown", "5")]
    public void InvalidArgumentsAreReported(params string[] arguments)
    {
        Assert.False(BenchmarkOptions.Parse(arguments, out var options, out var problem));
        Assert.Null(options);
        Assert.NotEqual("", problem);
    }
}
