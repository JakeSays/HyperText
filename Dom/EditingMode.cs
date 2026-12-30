namespace HyperText.Dom;

/// <summary>What the <c>contenteditable</c> attribute of an element says.</summary>
public enum EditingMode
{
    /// <summary>The attribute is missing or not valid. The element is like its parent.</summary>
    Inherit,

    /// <summary>The user can edit the content.</summary>
    Editable,

    /// <summary>The user can edit the text of the content, but not its format.</summary>
    PlainText,

    /// <summary>The user cannot edit the content.</summary>
    ReadOnly,
}
