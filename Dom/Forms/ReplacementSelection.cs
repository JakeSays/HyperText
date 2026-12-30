namespace HyperText.Dom.Forms;

/// <summary>What is selected after a part of the text in a form field was replaced.</summary>
public enum ReplacementSelection
{
    /// <summary>The same text as before, as far as possible.</summary>
    Preserve,

    /// <summary>The new text.</summary>
    Select,

    /// <summary>Nothing. The cursor is in front of the new text.</summary>
    Start,

    /// <summary>Nothing. The cursor is behind the new text.</summary>
    End,
}
