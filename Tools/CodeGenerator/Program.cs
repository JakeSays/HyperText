using System;

namespace HyperText.CodeGenerator;

internal static class Program
{
    public static int Main(string[] arguments)
    {
        var tool = new GeneratorTool(Console.Out, Console.Error, "code-generator", GeneratedFileSet.DefinitionDirectory, GeneratedFileSet.Create);
        var exitCode = tool.Run(arguments);
        return (int)exitCode;
    }
}
