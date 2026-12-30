namespace HyperText.Editing.Formats;

/// <summary>Whether the selected content has a format.</summary>
public enum FormatState
{
    /// <summary>Nothing in the selection has the format.</summary>
    Off,

    /// <summary>The whole selection has the format.</summary>
    On,

    /// <summary>Only a part of the selection has the format.</summary>
    Mixed,
}
