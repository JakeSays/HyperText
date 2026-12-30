namespace HyperText.Dom;

/// <summary>What a <see cref="MutationRecord" /> is about.</summary>
public enum MutationKind
{
    /// <summary>An attribute of the target changed.</summary>
    Attributes,

    /// <summary>The text of the target changed.</summary>
    CharacterData,

    /// <summary>The target got or lost children.</summary>
    ChildList,
}
