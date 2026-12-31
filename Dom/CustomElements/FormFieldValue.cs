using HyperText.Dom.Forms;

namespace HyperText.Dom.CustomElements;

/// <summary>What a custom form field submits: a text, a file or several complete entries.</summary>
public sealed class FormFieldValue
{
    /// <summary>The text, or null.</summary>
    public string? Text { get; }

    /// <summary>The file, or null.</summary>
    public HostFile? File { get; }

    /// <summary>The entries, or null.</summary>
    public FormData? Data { get; }

    /// <summary>Creates a value from a text.</summary>
    /// <param name="text">The text.</param>
    public FormFieldValue(string text)
    {
        Text = text;
    }

    /// <summary>Creates a value from a file.</summary>
    /// <param name="file">The file.</param>
    public FormFieldValue(HostFile file)
    {
        File = file;
    }

    /// <summary>
    /// Creates a value from several entries. The name of the field does not matter then.
    /// </summary>
    /// <param name="data">The entries, which are copied.</param>
    public FormFieldValue(FormData data)
    {
        Data = data.Clone();
    }

    /// <summary>Converts a text into a value.</summary>
    /// <param name="text">The text, or null.</param>
    public static implicit operator FormFieldValue?(string? text)
    {
        return text is null
            ? null
            : new FormFieldValue(text);
    }

    /// <summary>Converts a file into a value.</summary>
    /// <param name="file">The file, or null.</param>
    public static implicit operator FormFieldValue?(HostFile? file)
    {
        return file is null
            ? null
            : new FormFieldValue(file);
    }

    /// <summary>Converts entries into a value.</summary>
    /// <param name="data">The entries, or null.</param>
    public static implicit operator FormFieldValue?(FormData? data)
    {
        return data is null
            ? null
            : new FormFieldValue(data);
    }
}
