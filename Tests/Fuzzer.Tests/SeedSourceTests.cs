using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Xunit;

namespace HyperText.Fuzzer.Tests;

public sealed class SeedSourceTests : IDisposable
{
    private const int LoadCount = 50;

    private readonly ScratchDirectory _directory = new();

    [Fact]
    public void TheHtmlPartOfAMessageIsDecoded()
    {
        const string Message = """
            From: a@example.com
            Subject: test
            MIME-Version: 1.0
            Content-Type: multipart/alternative; boundary=x

            --x
            Content-Type: text/plain

            plain
            --x
            Content-Type: text/html; charset=koi8-r
            Content-Transfer-Encoding: base64

            PHA+4Q==
            --x--

            """;
        _directory.AddFile("deep/down/message.eml", Message);
        var seed = LoadSeed();
        Assert.Equal("koi8-r", seed.Charset);
        Assert.Equal("<p>\u00E1", Encoding.Latin1.GetString(seed.Bytes));
    }

    [Fact]
    public void AnHtmlFileIsUsedAsItIs()
    {
        _directory.AddFile("page.html", "<p>page");
        _directory.AddFile("other.txt", "not a seed");
        var seed = LoadSeed();
        Assert.Null(seed.Charset);
        Assert.Equal("<p>page", Encoding.Latin1.GetString(seed.Bytes));
    }

    // A message that lacks HTML must not end the run.
    [Theory]
    [InlineData("")]
    [InlineData("no message at all")]
    [InlineData("From: a@example.com\nContent-Type: text/plain\n\nplain")]
    public void AnUnusableMessageIsReplaced(string message)
    {
        _directory.AddFile("message.eml", message);
        Assert.NotEmpty(LoadSeed().Bytes);
    }

    [Fact]
    public void WithoutFilesTheSeedsAreBuiltIn()
    {
        var seeds = new SeedSource([]);
        var random = new Random(1);
        var lengths = new HashSet<int>();
        foreach (var number in Enumerable.Range(0, LoadCount))
        {
            lengths.Add(seeds.Load(random).Bytes.Length);
        }

        Assert.Equal(0, seeds.FileCount);
        Assert.True(lengths.Count > 1);
    }

    public void Dispose()
    {
        _directory.Dispose();
    }

    private Seed LoadSeed()
    {
        var seeds = new SeedSource([_directory.Path]);
        Assert.Equal(1, seeds.FileCount);
        return seeds.Load(new Random(1));
    }
}
