namespace HyperText.Dom.Forms;

/// <summary>A name with a value or a file, which a form submits.</summary>
public sealed class FormDataEntry
{
    /// <summary>The name of the form field.</summary>
    public string Name { get; }

    /// <summary>The value. For a file, this is its name.</summary>
    public string Value { get; }

    /// <summary>The file, or null if the entry is a text.</summary>
    public HostFile? File { get; }

    /// <summary>Creates an entry with a text.</summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The text.</param>
    public FormDataEntry(string name, string value)
    {
        Name = name;
        Value = value;
    }

    /// <summary>Creates an entry with a file.</summary>
    /// <param name="name">The name.</param>
    /// <param name="file">The file.</param>
    /// <param name="fileName">Another name for the file, or null.</param>
    public FormDataEntry(string name, HostFile file, string? fileName = null)
    {
        Name = name;
        File = file;
        Value = fileName ?? file.Name;
    }
}
