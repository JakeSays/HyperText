using System;

namespace HyperText.Dom;

/// <summary>Where one node is, seen from another one. Several values can be true at once.</summary>
[Flags]
public enum TreePositions
{
    /// <summary>Both are the same node.</summary>
    Same = 0,

    /// <summary>
    /// The nodes are in different trees. Their order is arbitrary then, but stays the same.
    /// </summary>
    Disconnected = 1,

    /// <summary>The other node is earlier in document order.</summary>
    Preceding = 2,

    /// <summary>The other node is later in document order.</summary>
    Following = 4,

    /// <summary>The other node contains this one.</summary>
    Contains = 8,

    /// <summary>The other node is inside of this one.</summary>
    ContainedBy = 16,

    /// <summary>The standard does not define the order of these two nodes.</summary>
    ImplementationSpecific = 32,
}
