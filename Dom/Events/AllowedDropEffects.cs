using System;

namespace HyperText.Dom.Events;

/// <summary>What the source of a drag allows.</summary>
[Flags]
public enum AllowedDropEffects
{
    /// <summary>The content cannot be dropped anywhere.</summary>
    None = 0,

    /// <summary>The target can get a copy.</summary>
    Copy = 0x1,

    /// <summary>The target can get a link to the content.</summary>
    Link = 0x2,

    /// <summary>The target can get the content itself.</summary>
    Move = 0x4,

    /// <summary>Everything is allowed.</summary>
    All = Copy | Link | Move,

    /// <summary>The source has not decided yet, so the usual rules count.</summary>
    Uninitialized = 0x8,
}
