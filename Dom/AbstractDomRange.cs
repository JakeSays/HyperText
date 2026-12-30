namespace HyperText.Dom;

/// <summary>A part of a document between two positions.</summary>
public abstract class AbstractDomRange
{
    /// <summary>Where the range starts.</summary>
    public abstract DomPosition Start { get; }

    /// <summary>Where the range ends.</summary>
    public abstract DomPosition End { get; }

    /// <summary>Whether the start and the end are the same place.</summary>
    public bool IsCollapsed => Start == End;

    private protected AbstractDomRange()
    {
    }
}
