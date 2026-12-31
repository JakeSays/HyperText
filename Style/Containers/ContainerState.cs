using System.Collections.Generic;
using HyperText.Css.Conditions;
using HyperText.Dom;

namespace HyperText.Style.Containers;

// An element that the styles of others depend on
internal sealed class ContainerState
{
    public ContainerSize Size { get; set; }

    // Whether a length of another element has a unit such as "cqw", which relates to this size.
    public bool IsUsedByUnits { get; set; }

    // The tested conditions with their results. The tree is that of the style sheet with the
    // condition.
    public Dictionary<(CssCondition Condition, ContainerNode? Tree), bool> Results { get; } = [];
}
