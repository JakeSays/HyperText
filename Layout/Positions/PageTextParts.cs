using System.Collections.Generic;
using HyperText.Dom;

namespace HyperText.Layout.Positions;

// All texts and images of a page with their numbers. The list consists of sections, so that a
// change in a large page does not copy everything.
internal sealed class PageTextParts
{
    private readonly List<PageTextSection> _sections = [];

    // The parts after the last section
    private readonly List<PageTextPart> _otherParts = [];

    // The section that was used last. Most calls are for the same one again.
    private int _lastSection;

    public int Count { get; private set; }

    public PageTextPart this[int index]
    {
        get
        {
            var section = _sections[_lastSection];
            if (index < section.Start || index >= section.End)
            {
                _lastSection = FindSection(index);
                section = _sections[_lastSection];
            }

            return section.Parts[index - section.Start];
        }
    }

    public IEnumerator<PageTextPart> GetEnumerator()
    {
        foreach (var section in _sections)
        {
            foreach (var part in section.Parts)
            {
                yield return part;
            }
        }
    }

    public void Add(PageTextPart part)
    {
        _otherParts.Add(part);
        Count++;
    }

    public void Add(PageTextSection section)
    {
        Finish();
        section.Start = Count;
        Count += section.Parts.Length;
        _sections.Add(section);
    }

    // Ends the list after the last part.
    public void Finish()
    {
        if (_otherParts.Count > 0)
        {
            _sections.Add(new PageTextSection([.. _otherParts]) { Start = Count - _otherParts.Count });
            _otherParts.Clear();
        }
    }

    public void AddBoxedNodes(List<Node> nodes)
    {
        foreach (var section in _sections)
        {
            section.AddBoxedNodes(nodes);
        }
    }

    // The last section that starts at the part or before it. Empty sections have the same start as
    // the next one.
    private int FindSection(int index)
    {
        var low = 0;
        var high = _sections.Count - 1;
        while (low < high)
        {
            var middle = low + ((high - low + 1) / 2);
            if (_sections[middle].Start <= index)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }
}
