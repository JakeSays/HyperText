namespace HyperText.Dom;

/// <summary>A place at the edge of an element.</summary>
public enum AdjacentPosition
{
    /// <summary>Directly before the element.</summary>
    BeforeBegin,

    /// <summary>Inside the element, before its first child.</summary>
    AfterBegin,

    /// <summary>Inside the element, after its last child.</summary>
    BeforeEnd,

    /// <summary>Directly after the element.</summary>
    AfterEnd,
}
