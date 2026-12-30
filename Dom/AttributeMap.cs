using System.Collections;
using System.Collections.Generic;

namespace HyperText.Dom;

/// <summary>A live list of the attributes of an element in the form of nodes.</summary>
public sealed class AttributeMap : IEnumerable<AttributeNode>
{
    private readonly Element _element;

    /// <summary>The number of attributes.</summary>
    public int Count => _element.Attributes.Entries.Length;

    /// <summary>Returns an attribute by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The attribute, or null if the position is outside of the list.</returns>
    public AttributeNode? this[int index] => index >= 0 && index < Count
        ? _element.GetAttributeNode(_element.Attributes.Entries[index].Name)
        : null;

    /// <summary>Finds an attribute.</summary>
    /// <param name="qualifiedName">The name with its prefix, as it is in the markup.</param>
    /// <returns>The attribute, or null if the element lacks it.</returns>
    public AttributeNode? this[string qualifiedName] => _element.GetAttributeNode(qualifiedName);

    internal AttributeMap(Element element)
    {
        _element = element;
    }

    /// <summary>Finds an attribute.</summary>
    /// <param name="namespaceAddress">The address of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name.</param>
    /// <returns>The attribute, or null if the element lacks it.</returns>
    public AttributeNode? FindWithNamespace(string? namespaceAddress, string localName)
    {
        return _element.GetAttributeNodeWithNamespace(namespaceAddress, localName);
    }

    /// <summary>Adds an attribute, in place of the one with the same name if there is one.</summary>
    /// <param name="attribute">The attribute, which must not belong to another element.</param>
    /// <returns>The former attribute, or null.</returns>
    /// <exception cref="DomException">The attribute belongs to another element.</exception>
    public AttributeNode? Set(AttributeNode attribute)
    {
        return _element.SetAttributeNode(attribute);
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="qualifiedName">The name with its prefix, as it is in the markup.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="DomException">The element lacks the attribute.</exception>
    public AttributeNode Remove(string qualifiedName)
    {
        return Remove(_element.GetAttributeNode(qualifiedName));
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="namespaceAddress">The address of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="DomException">The element lacks the attribute.</exception>
    public AttributeNode RemoveWithNamespace(string? namespaceAddress, string localName)
    {
        return Remove(_element.GetAttributeNodeWithNamespace(namespaceAddress, localName));
    }

    /// <summary>Lists the attributes. The element can change in the meantime.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<AttributeNode> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return this[i]!;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private AttributeNode Remove(AttributeNode? attribute)
    {
        return attribute is null
            ? throw new DomException(DomErrorKind.NotFound, "The element lacks this attribute.")
            : _element.RemoveAttributeNode(attribute);
    }
}
