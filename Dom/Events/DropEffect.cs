namespace HyperText.Dom.Events;

/// <summary>The effect of dropping content.</summary>
public enum DropEffect
{
    /// <summary>The content cannot be dropped here.</summary>
    None,

    /// <summary>The target gets a copy.</summary>
    Copy,

    /// <summary>The target gets a link to the content.</summary>
    Link,

    /// <summary>The target gets the content, and the source loses it.</summary>
    Move,
}
