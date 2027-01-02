namespace HyperText.CodeGenerator;

/// <summary>A file that the tool creates from the definitions.</summary>
public abstract class GeneratedOutput
{
    /// <summary>The path relative to the repository, with forward slashes.</summary>
    public string Path { get; }

    /// <summary>Creates the description of a file.</summary>
    /// <param name="path">The path relative to the repository, with forward slashes.</param>
    protected GeneratedOutput(string path)
    {
        Path = path;
    }

    /// <summary>Checks whether an existing file is up to date.</summary>
    /// <param name="content">The bytes of the existing file.</param>
    /// <returns>True if the file does not need to change.</returns>
    public abstract bool Matches(byte[] content);

    /// <summary>Creates the file.</summary>
    /// <returns>The bytes of the file.</returns>
    public abstract byte[] CreateContent();
}
