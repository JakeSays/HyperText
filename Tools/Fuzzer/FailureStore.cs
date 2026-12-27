using System.IO;

namespace Std.Html.Fuzzer;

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
        var charset = fuzzCase.Charset is null
            ? "none"
            : $"'{fuzzCase.Charset}'";
        var description = $"""
            case: {fuzzCase.Number}
            charset: {charset}
            context: {fuzzCase.ContextElement.Name.Namespace} {fuzzCase.ContextElement.Name}
            node limit: {fuzzCase.ParserOptions.MaximumNodeCount}
            open element limit: {fuzzCase.ParserOptions.MaximumOpenElementCount}
            depth limit: {fuzzCase.ParserOptions.MaximumTreeDepth}
            sanitizer: {fuzzCase.SanitizerRules is not null}

            {problem}

            """;
        File.WriteAllBytes(GetPath(fuzzCase, "html"), fuzzCase.Bytes);
        File.WriteAllText(GetPath(fuzzCase, "txt"), description);
    }

    private string GetPath(FuzzCase fuzzCase, string extension)
    {
        return Path.Combine(_directory, $"case-{fuzzCase.Number}.{extension}");
    }
}
