using System.Collections.Immutable;

namespace HyperText.Dom;

/// <summary>Which changes a <see cref="MutationObserver" /> learns about.</summary>
public sealed class MutationObserverOptions
{
    /// <summary>Whether to observe the children.</summary>
    public bool ObservesChildren { get; }

    /// <summary>Whether to observe the attributes.</summary>
    public bool ObservesAttributes { get; }

    /// <summary>
    /// Whether to observe the text of text nodes, comments and processing instructions.
    /// </summary>
    public bool ObservesText { get; }

    /// <summary>Whether to observe everything below the node too.</summary>
    public bool ObservesSubtree { get; }

    /// <summary>Whether the records contain the former values of attributes.</summary>
    public bool KeepsAttributeValues { get; }

    /// <summary>Whether the records contain the former text.</summary>
    public bool KeepsText { get; }

    /// <summary>
    /// The attributes to observe, by their unprefixed name, or null for all of them.
    /// </summary>
    public ImmutableArray<string>? AttributeFilter { get; }

    /// <summary>Creates the options.</summary>
    /// <param name="observesChildren">Whether to observe the children.</param>
    /// <param name="observesAttributes">
    /// Whether to observe the attributes. If this is null, the values of the two arguments for
    /// attributes decide.
    /// </param>
    /// <param name="observesText">
    /// Whether to observe text. If this is null, the value of <paramref name="keepsText" />
    /// decides.
    /// </param>
    /// <param name="observesSubtree">Whether to observe everything below the node too.</param>
    /// <param name="keepsAttributeValues">
    /// Whether the records contain the former values of attributes.
    /// </param>
    /// <param name="keepsText">Whether the records contain the former text.</param>
    /// <param name="attributeFilter">
    /// The attributes to observe, by their unprefixed name, or null for all of them.
    /// </param>
    /// <exception cref="DomException">
    /// Nothing would be observed, or two arguments contradict each other.
    /// </exception>
    public MutationObserverOptions(
        bool observesChildren = false,
        bool? observesAttributes = null,
        bool? observesText = null,
        bool observesSubtree = false,
        bool keepsAttributeValues = false,
        bool keepsText = false,
        ImmutableArray<string>? attributeFilter = null)
    {
        ObservesChildren = observesChildren;
        ObservesAttributes = observesAttributes ?? (keepsAttributeValues || attributeFilter is not null);
        ObservesText = observesText ?? keepsText;
        ObservesSubtree = observesSubtree;
        KeepsAttributeValues = keepsAttributeValues;
        KeepsText = keepsText;
        AttributeFilter = attributeFilter;
        var isContradiction = (!ObservesAttributes && (keepsAttributeValues || attributeFilter is not null)) || (!ObservesText && keepsText);
        if (isContradiction || !(ObservesChildren || ObservesAttributes || ObservesText))
        {
            throw new DomException(DomErrorKind.InvalidModification, "The options contradict each other, or they do not include any change.");
        }
    }

    internal bool IncludesAttribute(AttributeName name)
    {
        return ObservesAttributes && (AttributeFilter is not { } filter || (name.Namespace is MarkupNamespace.None && filter.Contains(name.LocalName)));
    }
}
