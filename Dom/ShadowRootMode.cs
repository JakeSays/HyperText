namespace HyperText.Dom;

/// <summary>Whether the page around a shadow tree is meant to have access to it.</summary>
/// <remarks>
/// Browsers hide a closed shadow root from scripts. This control does not run scripts, so the value
/// is only information here. Both kinds are displayed.
/// </remarks>
public enum ShadowRootMode
{
    /// <summary>The shadow root is accessible from outside.</summary>
    Open,

    /// <summary>The shadow root is private to the element.</summary>
    Closed,
}
