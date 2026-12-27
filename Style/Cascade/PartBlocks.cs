using System.Collections.Generic;
using Std.Html.Css.Selectors;

namespace Std.Html.Style.Cascade;

// The blocks that apply to a part of an element, such as "::before".
internal sealed class PartBlocks
{
    public CssPseudoElement PseudoElement { get; }

    public string Name { get; }

    public List<MatchedBlock> Blocks { get; } = [];

    public PartBlocks(CssPseudoElement pseudoElement, string name)
    {
        PseudoElement = pseudoElement;
        Name = name;
    }
}
