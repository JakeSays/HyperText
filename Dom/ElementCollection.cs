using System.Collections;
using System.Collections.Generic;

namespace HyperText.Dom;

/// <summary>A live collection of elements: it always shows the current state of the tree.</summary>
/// <remarks>
/// A loop that adds or removes elements changes the collection at the same time. Copy it first if
/// this is not intended.
/// </remarks>
public class ElementCollection : IEnumerable<Element>
{
    private readonly LiveSequence _elements;

    /// <summary>The number of elements.</summary>
    public int Count => _elements.Count;

    /// <summary>Returns an element by its position.</summary>
    /// <param name="index">The position, starting at 0.</param>
    /// <returns>The element, or null if the position is outside of the collection.</returns>
    public Element? this[int index] => (Element?)_elements.Find(index);

    internal ElementCollection(LiveSequence elements)
    {
        _elements = elements;
    }

    /// <summary>Finds the first element with an id or a name.</summary>
    /// <param name="name">
    /// The value of the <c>id</c> attribute, or of the <c>name</c> attribute of an HTML element.
    /// </param>
    /// <returns>The element, or null if the name does not occur.</returns>
    public Element? FindByName(string name)
    {
        foreach (var element in this)
        {
            if (HasName(element, name))
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>Lists the elements. Changes of the tree affect the rest of the loop.</summary>
    /// <returns>An enumerator.</returns>
    public IEnumerator<Element> GetEnumerator()
    {
        for (var i = 0; this[i] is { } element; i++)
        {
            yield return element;
        }
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private protected static bool HasName(Element element, string name)
    {
        return name is not ""
            && (element.Attributes.Id == name || (element.Name.Namespace is MarkupNamespace.Html && element.GetAttribute(HtmlAttribute.Name) == name));
    }
}
