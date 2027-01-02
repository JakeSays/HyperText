using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace HyperText.CodeGenerator.Tests;

public sealed class GeneratorToolTests
{
    private const string DefinitionDirectory = GeneratedFileSet.DefinitionDirectory;
    private const string TagFile = "Dom/Generated/HtmlTag.cs";
    private const string CaseTableFile = "Parsing/Generated/SvgElementCase.cs";

    private static string RepositoryDirectory { get; } = typeof(GeneratorToolTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key is "RepositoryDirectory")
        .Value!;

    private readonly StringWriter _output = new();
    private readonly StringWriter _errors = new();

    [Fact]
    public void TheFilesInTheRepositoryMatchTheirDefinitions()
    {
        var exitCode = Run("--check", RepositoryDirectory);
        Assert.Equal("", _output.ToString());
        Assert.Equal("", _errors.ToString());
        Assert.Equal(ExitCode.Success, exitCode);
    }

    [Fact]
    public void MissingFilesAreCreatedOnce()
    {
        using var scratch = new ScratchDirectory();
        AddDefinitions(scratch);
        Assert.Equal(ExitCode.OutOfDate, Run("--check", scratch.Path));
        Assert.False(File.Exists(Path.Combine(scratch.Path, TagFile)));

        Assert.Equal(ExitCode.Success, Run(scratch.Path));
        Assert.Contains("Td,", File.ReadAllText(Path.Combine(scratch.Path, TagFile)));
        Assert.Equal(ExitCode.Success, Run("--check", scratch.Path));

        _output.GetStringBuilder().Clear();
        Assert.Equal(ExitCode.Success, Run(scratch.Path));
        Assert.Equal("", _output.ToString());
    }

    [Fact]
    public void ACaseTableOnlyHasNamesWithCapitalLetters()
    {
        using var scratch = new ScratchDirectory();
        AddDefinitions(scratch);
        Assert.Equal(ExitCode.Success, Run(scratch.Path));
        var source = File.ReadAllText(Path.Combine(scratch.Path, CaseTableFile));
        Assert.Contains("\"foreignObject\"", source);
        Assert.DoesNotContain("\"path\"", source);
    }

    [Fact]
    public void ACheckReportsAChangedFileAndLeavesItAlone()
    {
        using var scratch = new ScratchDirectory();
        AddDefinitions(scratch);
        Run(scratch.Path);
        var path = scratch.AddFile(TagFile, "changed");
        _output.GetStringBuilder().Clear();

        Assert.Equal(ExitCode.OutOfDate, Run("--check", scratch.Path));
        Assert.Equal($"{TagFile} does not match its definition", _output.ToString().Trim());
        Assert.Equal("changed", File.ReadAllText(path));
    }

    [Fact]
    public void AnInvalidDefinitionStopsTheTool()
    {
        using var scratch = new ScratchDirectory();
        AddDefinitions(scratch);
        scratch.AddFile($"{DefinitionDirectory}/SvgElements.txt", "b\na\n");
        Assert.Equal(ExitCode.InvalidDefinition, Run(scratch.Path));
        Assert.Contains("SvgElements.txt:2:", _errors.ToString());
        Assert.False(File.Exists(Path.Combine(scratch.Path, TagFile)));
    }

    [Fact]
    public void ADirectoryWithoutDefinitionsIsReported()
    {
        using var scratch = new ScratchDirectory();
        Assert.Equal(ExitCode.InvalidDefinition, Run(scratch.Path));
        Assert.NotEqual("", _errors.ToString());
    }

    [Theory]
    [InlineData()]
    [InlineData("--check")]
    [InlineData("a", "b")]
    [InlineData("--check", "a", "b")]
    public void WrongArgumentsShowTheUsage(params string[] arguments)
    {
        Assert.Equal(ExitCode.InvalidArguments, Run(arguments));
        Assert.StartsWith("Usage: code-generator", _errors.ToString());
    }

    private static void AddDefinitions(ScratchDirectory scratch)
    {
        var directory = Path.Combine(RepositoryDirectory, DefinitionDirectory);
        foreach (var path in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
        {
            var name = Path.GetRelativePath(directory, path);
            scratch.AddFile($"{DefinitionDirectory}/{name}", File.ReadAllText(path));
        }
    }

    private ExitCode Run(params string[] arguments)
    {
        var tool = new GeneratorTool(_output, _errors, "code-generator", DefinitionDirectory, GeneratedFileSet.Create);
        return tool.Run(arguments);
    }
}
