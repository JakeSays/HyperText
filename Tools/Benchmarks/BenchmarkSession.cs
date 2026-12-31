using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace HyperText.Benchmarks;

// Repeats each operation and reports the fastest round. The others include the work of the compiler
// and of other programs.
internal sealed class BenchmarkSession
{
    // The runtime replaces the code of a method with a faster version after a number of calls.
    private const int MinimumRoundCount = 10;
    private const double BytesPerMegabyte = 1_000_000;

    private readonly BenchmarkInput _input;
    private readonly TimeSpan _duration;
    private readonly TextWriter _output;

    public BenchmarkSession(BenchmarkInput input, TimeSpan duration, TextWriter output)
    {
        _input = input;
        _duration = duration;
        _output = output;
    }

    public void Run()
    {
        var treeSize = _input.TreeSize / BytesPerMegabyte;
        var sizePerNode = (double)_input.TreeSize / _input.NodeCount;
        WriteLine($"{_input.MessageCount} messages, {_input.CharacterCount} characters, {_input.NodeCount} nodes");
        WriteLine($"The trees keep {treeSize:F1} MB, {sizePerNode:F0} bytes per node.");

        // The second column is the part of the time in which the garbage collector stopped the
        // program.
        WriteLine($"{"",-20}{"ms",10}{"GC ms",10}{"ns/node",10}{"ns/char",10}{"bytes/node",12}");
        Measure("decode", _input.Decode);
        Measure("parse", _input.Parse);
        Measure("visit nodes", _input.VisitNodes);
        Measure("read attributes", _input.ReadAttributes);
        Measure("read text", _input.ReadText);
        Measure("copy", _input.Copy);
        Measure("compare", _input.Compare);
        Measure("serialize", _input.Serialize);
        Measure("change attributes", _input.ChangeAttributes);
        Measure("move text nodes", _input.MoveTextNodes);
    }

    private void Measure(string name, Action operation)
    {
        var fastest = TimeSpan.MaxValue;
        var pause = TimeSpan.Zero;
        var allocatedSize = 0L;
        var start = Stopwatch.GetTimestamp();
        for (var round = 0; round < MinimumRoundCount || Stopwatch.GetElapsedTime(start) < _duration; round++)
        {
            var sizeBefore = GC.GetAllocatedBytesForCurrentThread();
            var pauseBefore = GC.GetTotalPauseDuration();
            var roundStart = Stopwatch.GetTimestamp();
            operation();
            var elapsed = Stopwatch.GetElapsedTime(roundStart);
            allocatedSize = GC.GetAllocatedBytesForCurrentThread() - sizeBefore;
            if (elapsed < fastest)
            {
                fastest = elapsed;
                pause = GC.GetTotalPauseDuration() - pauseBefore;
            }
        }

        var timePerNode = fastest.TotalNanoseconds / _input.NodeCount;
        var timePerCharacter = fastest.TotalNanoseconds / _input.CharacterCount;
        var sizePerNode = (double)allocatedSize / _input.NodeCount;
        WriteLine($"{name,-20}{fastest.TotalMilliseconds,10:F2}{pause.TotalMilliseconds,10:F2}{timePerNode,10:F1}{timePerCharacter,10:F2}{sizePerNode,12:F0}");
    }

    private void WriteLine(FormattableString line)
    {
        _output.WriteLine(line.ToString(CultureInfo.InvariantCulture));
    }
}
