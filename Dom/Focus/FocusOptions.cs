namespace HyperText.Dom.Focus;

/// <summary>How an element gets the focus.</summary>
public sealed class FocusOptions
{
    /// <summary>
    /// Whether the document stays where it is, even if the element is not visible.
    /// </summary>
    public bool PreventsScrolling { get; set; }

    /// <summary>
    /// Whether the element shows that it has the focus, or null for the usual behavior. Programs
    /// usually show it after the user pressed a key, and not after a click.
    /// </summary>
    public bool? IsFocusVisible { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public FocusOptions()
    {
    }
}
