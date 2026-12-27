using System;
using Xunit;

namespace Std.Html.Benchmarks.Tests;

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
    [InlineData("mail", "--unknown", "5")]
    public void InvalidArgumentsAreReported(params string[] arguments)
    {
        Assert.False(BenchmarkOptions.Parse(arguments, out var options, out var problem));
        Assert.Null(options);
        Assert.NotEqual("", problem);
    }
}
