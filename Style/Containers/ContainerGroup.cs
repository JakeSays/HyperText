using System.Collections.Immutable;
using HyperText.Css.Conditions;
using HyperText.Dom;

namespace HyperText.Style.Containers;

// The conditions around the rules in "@container". Such rules can be inside of each other, and then
// all of them have to apply.
internal sealed class ContainerGroup
{
    // One of these has to apply.
    public ImmutableArray<ContainerSelector> Selectors { get; }

    public ContainerGroup? Outer { get; }

    // The document or shadow root with the style sheet, or null for that of the host. Functions in
    // the conditions relate to it.
    public ContainerNode? Tree { get; }

    public ContainerGroup(ImmutableArray<CssContainerQuery> queries, ContainerGroup? outer, ContainerNode? tree)
    {
        Tree = tree;
        Selectors = ImmutableArray.CreateRange(queries, static query => new ContainerSelector(query.Name, query.Condition));
        Outer = outer;
    }
}
