using System.Collections.Generic;
using HyperText.Css.Selectors;

namespace HyperText.Style.Cascade;

// The blocks that apply to a part of an element, such as "::before".
internal sealed class PartBlocks
{
    // The part around this one, for example in "::before::marker", or null for a part of the
    // element itself
    public CssPseudoElement? Owner { get; }

    public CssPseudoElement PseudoElement { get; }

    public string Name { get; }

    public List<MatchedBlock> Blocks { get; } = [];

    public PartBlocks(CssPseudoElement? owner, CssPseudoElement pseudoElement, string name)
    {
        Owner = owner;
        PseudoElement = pseudoElement;
        Name = name;
    }
}
