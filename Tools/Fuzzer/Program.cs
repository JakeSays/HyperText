using System;

namespace HyperText.Fuzzer;

internal static class Program
{
    public static int Main(string[] arguments)
    {
        var tool = new FuzzerTool(Console.Out, Console.Error, HtmlFuzzer.Description);
        var exitCode = tool.Run(arguments);
        return (int)exitCode;
    }
}
