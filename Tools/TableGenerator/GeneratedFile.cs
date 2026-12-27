namespace Std.Html.TableGenerator;

internal sealed class GeneratedFile
{
    // Relative to the repository, with forward slashes.
    public string Path { get; }

    public string Text { get; }

    public GeneratedFile(string path, string text)
    {
        Path = path;
        Text = text;
    }
}
