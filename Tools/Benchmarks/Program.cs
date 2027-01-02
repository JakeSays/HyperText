using System;

namespace HyperText.Benchmarks;

internal static class Program
{
    public static int Main(string[] arguments)
    {
        var tool = new BenchmarkTool(Console.Out, Console.Error, HtmlBenchmarks.Description);
        var exitCode = tool.Run(arguments);
        return (int)exitCode;
    }
}
