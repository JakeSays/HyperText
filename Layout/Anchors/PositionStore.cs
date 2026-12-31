using System.Collections.Generic;
using System.Linq;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Layout.Anchors;

// The memories of all boxes with several positions. Boxes are often created again, so the memories
// belong to the elements.
internal sealed class PositionStore
{
    private readonly Dictionary<(Element Source, CssPseudoElement? Part), PositionMemory> _memories = [];

    // The number of the current picture of the page. There can be several layouts for each of them.
    public int Frame { get; private set; } = 1;

    // The part is null for the box of the element itself.
    public PositionMemory FindMemory(Element element, CssPseudoElement? part)
    {
        var key = (element, part);
        if (!_memories.TryGetValue(key, out var memory))
        {
            memory = new PositionMemory(this);
            _memories.Add(key, memory);
        }

        return memory;
    }

    // Ends all layouts for the current picture of the page.
    public void FinishFrame()
    {
        Frame++;
        foreach (var key in _memories.Keys.ToArray())
        {
            if (!key.Source.IsConnected)
            {
                _memories.Remove(key);
            }
        }
    }
}
