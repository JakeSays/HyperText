using System.Collections.Immutable;
using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>
/// An element that a sanitizer keeps, with rules for the attributes of this element only.
/// </summary>
public sealed class SanitizerElement
{
    /// <summary>The name of the element.</summary>
    public ElementName Name { get; }

    /// <summary>
    /// The attributes to keep in addition to those for all elements, or null if the element does
    /// not have such a list.
    /// </summary>
    public ImmutableList<AttributeName>? AllowedAttributes { get; }

    /// <summary>
    /// The attributes to remove, or null if the element does not have such a list.
    /// </summary>
    public ImmutableList<AttributeName>? RemovedAttributes { get; }

    /// <summary>
    /// Creates a rule for an element to which only the general rules for attributes apply.
    /// </summary>
    /// <param name="name">The name of the element.</param>
    public SanitizerElement(ElementName name)
        : this(name, null, null)
    {
    }

    /// <summary>Creates a rule for an element that has rules of its own for attributes.</summary>
    /// <param name="name">The name of the element.</param>
    /// <param name="allowedAttributes">
    /// The attributes to keep in addition to those for all elements, or null.
    /// </param>
    /// <param name="removedAttributes">The attributes to remove, or null.</param>
    public SanitizerElement(ElementName name, ImmutableList<AttributeName>? allowedAttributes, ImmutableList<AttributeName>? removedAttributes)
    {
        Name = name;
        AllowedAttributes = allowedAttributes;
        RemovedAttributes = removedAttributes;
    }
}
