using System;

namespace Std.Html.CodeGenerator;

internal static class Program
{
    public static int Main(string[] arguments)
    {
        var tool = new GeneratorTool(Console.Out, Console.Error);
        var exitCode = tool.Run(arguments);
        return (int)exitCode;
    }
}
