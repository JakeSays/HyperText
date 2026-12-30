namespace HyperText.Style.Selectors;

// The names of parts of form fields that have an older name, too
internal static class FieldPartNames
{
    public const string FileButton = "file-selector-button";
    public const string OldFileButton = "-webkit-file-upload-button";

    // The style sheet can use both names, but everything else only uses the new one.
    public static string Normalize(string name)
    {
        return name is OldFileButton
            ? FileButton
            : name;
    }
}
