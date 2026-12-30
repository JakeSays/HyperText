using System.IO;

namespace HyperText.Fuzzer;

// Saves the input of failed cases, so that a test can be made from it.
internal sealed class FailureStore
{
    private readonly string _directory;

    public FailureStore(string directory)
    {
        _directory = directory;
    }

    public void Save(FuzzCase fuzzCase, string problem)
    {
        Directory.CreateDirectory(_directory);
        var description = $"""
            case: {fuzzCase.Number}
            {fuzzCase.Describe()}

            {problem}

            """;
        File.WriteAllBytes(GetPath(fuzzCase, fuzzCase.FileExtension), fuzzCase.Bytes);
        File.WriteAllText(GetPath(fuzzCase, "txt"), description);
    }

    private string GetPath(FuzzCase fuzzCase, string extension)
    {
        return Path.Combine(_directory, $"case-{fuzzCase.Number}.{extension}");
    }
}
