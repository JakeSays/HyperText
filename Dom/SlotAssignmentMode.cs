namespace HyperText.Dom;

/// <summary>How the children of an element find their slots in its shadow tree.</summary>
public enum SlotAssignmentMode
{
    /// <summary>The <c>slot</c> attribute of a child contains the name of its slot.</summary>
    ByName,

    /// <summary>Only code assigns nodes to slots.</summary>
    Manual,
}
