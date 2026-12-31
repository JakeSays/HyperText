namespace HyperText.Dom;

/// <summary>What the <c>hidden</c> attribute of an element says.</summary>
public enum HiddenState
{
    /// <summary>The attribute is missing.</summary>
    Visible,

    /// <summary>The element is not displayed.</summary>
    Hidden,

    /// <summary>
    /// The element is not displayed until a search in the page or a link leads to it.
    /// </summary>
    UntilFound,
}
