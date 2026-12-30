using System;
using System.Collections.Immutable;
using System.IO;
using System.Text;
using HyperText.Fuzzer;
using Xunit;

namespace HyperText.Benchmarks.Tests;

public sealed class BenchmarkToolTests : IDisposable
{
    private const string Markup = "<!DOCTYPE html><title>t</title><p class=a>one <b>two</b><p>three";

    private readonly string _directory = Path.Combine(AppContext.BaseDirectory, "scratch", Guid.NewGuid().ToString("N"));
    private readonly StringWriter _output = new();
    private readonly StringWriter _errors = new();

    public BenchmarkToolTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public void EveryOperationIsReported()
    {
        File.WriteAllText(Path.Combine(_directory, "a.html"), Markup);
        File.WriteAllText(Path.Combine(_directory, "b.html"), "<p>short");
        File.WriteAllText(Path.Combine(_directory, "c.eml"), "Subject: x\r\nContent-Type: text/plain\r\n\r\nNot HTML");
        var options = new BenchmarkOptions([_directory], 10, TimeSpan.Zero);
        Assert.Equal(ExitCode.Success, new BenchmarkTool(_output, _errors).Run(options));
        var output = _output.ToString();
        Assert.Contains("2 messages, ", output);
        Assert.Contains($"1 messages, {Markup.Length} characters, 12 nodes", output);
        Assert.Contains("parse ", output);
        Assert.Contains("move text nodes ", output);
        Assert.Equal("", _errors.ToString());
    }

    // The second message does not have enough text for typing.
    [Theory]
    [InlineData(BenchmarkKind.Pages, "2 messages, ", "change of styles ", " elements share a style on average.")]
    [InlineData(BenchmarkKind.Typing, "1 messages, ", "key press ", "undo of paste ")]
    internal void EveryStageIsReported(BenchmarkKind kind, string count, string firstStage, string lastStage)
    {
        File.WriteAllText(Path.Combine(_directory, "a.html"), "<!DOCTYPE html><style>p { color: red }</style><p>one <b>two</b><p>a longer text for the caret");
        File.WriteAllText(Path.Combine(_directory, "b.html"), "<p>short");
        var options = new BenchmarkOptions([_directory], 10, TimeSpan.Zero, kind);
        Assert.Equal(ExitCode.Success, new BenchmarkTool(_output, _errors).Run(options));
        var output = _output.ToString();
        Assert.StartsWith(count, output);
        Assert.Contains(firstStage, output);
        Assert.Contains(lastStage, output);
    }

    [Fact]
    public void TableContainsMedianOfEachMessage()
    {
        var clock = new StageClock();
        clock.Start();
        clock.End("one");
        clock.End("two");
        clock.End("one");
        Assert.Equal(["one", "two"], clock.Stages);
        var table = new TimeTable();
        table.Add(clock);
        table.Add(clock);
        Assert.Equal(2, table.MessageCount);
        table.Write(_output);
        Assert.Equal(3, _output.ToString().TrimEnd().Split('\n').Length);
    }

    // Otherwise each round would measure another tree.
    [Fact]
    public void TheOperationsRestoreTheTrees()
    {
        ImmutableArray<Seed> messages = [new Seed(Encoding.UTF8.GetBytes("<p class=a>one <b>two</b> three"), null)];
        var input = new BenchmarkInput(messages);
        input.Compare();
        Assert.Equal(1, input.Checksum);
        input.ChangeAttributes();
        input.MoveTextNodes();
        input.Compare();
        Assert.Equal(2, input.Checksum);
    }

    [Fact]
    public void InvalidArgumentsShowTheUsage()
    {
        Assert.Equal(ExitCode.InvalidArguments, Run());
        Assert.Contains(BenchmarkOptions.Usage, _errors.ToString());
    }

    [Fact]
    public void AMissingDirectoryIsReported()
    {
        Assert.Equal(ExitCode.InvalidArguments, Run(Path.Combine(_directory, "missing")));
        Assert.Contains("missing", _errors.ToString());
    }

    [Fact]
    public void ADirectoryWithoutMessagesIsReported()
    {
        Assert.Equal(ExitCode.InvalidArguments, Run(_directory));
        Assert.Contains("HTML", _errors.ToString());
    }

    public void Dispose()
    {
        Directory.Delete(_directory, true);
    }

    private ExitCode Run(params string[] arguments)
    {
        return new BenchmarkTool(_output, _errors).Run(arguments);
    }
}
