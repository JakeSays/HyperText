using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Style.Selectors;

// The positions of all elements with the same parent, for ":nth-child()" and its relatives. Counting them again for each
// element would be very slow for a parent with many children.
internal sealed class SiblingPositions
{
    private readonly Dictionary<Element, int> _positions = [];
    private readonly Dictionary<Element, int> _typePositions = [];
    private readonly Dictionary<ElementName, int> _typeCounts = [];

    public SiblingPositions(ContainerNode parent)
    {
        for (var child = parent.FirstElementChild; child is not null; child = child.NextElementSibling)
        {
            var typeCount = _typeCounts.GetValueOrDefault(child.Name) + 1;
            _typeCounts[child.Name] = typeCount;
            _typePositions.Add(child, typeCount);
            _positions.Add(child, _positions.Count + 1);
        }
    }

    // The first position is 1. From the end, the last element has this position.
    public int GetPosition(Element element, bool isFromEnd)
    {
        return isFromEnd
            ? _positions.Count - _positions[element] + 1
            : _positions[element];
    }

    // The position among the siblings with the same name.
    public int GetTypePosition(Element element, bool isFromEnd)
    {
        return isFromEnd
            ? _typeCounts[element.Name] - _typePositions[element] + 1
            : _typePositions[element];
    }

    public int Count => _positions.Count;
}
