using System;

namespace Std.Html.TableGenerator;

internal static class Program
{
    public static int Main(string[] arguments)
    {
        var tool = new GeneratorTool(Console.Out, Console.Error);
        var exitCode = tool.Run(arguments);
        return (int)exitCode;
    }
}
