namespace HyperText.Dom.Forms;

/// <summary>Which end of a selection moves when the user extends it.</summary>
public enum SelectionDirection
{
    /// <summary>It is not known.</summary>
    None,

    /// <summary>The later end moves.</summary>
    Forward,

    /// <summary>The earlier end moves.</summary>
    Backward,
}
