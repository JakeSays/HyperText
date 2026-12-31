using HyperText.Style.Containers;
using HyperText.Style.Selectors;

namespace HyperText.Style.Rules;

// Everything around a rule in a style sheet that decides about its meaning
internal sealed class RulePlace
{
    // The rules whose selectors "&" stands for
    public SelectorContext Context { get; private set; }

    // The layer, the scope and the conditions of "@container". They are null if there are none.
    public CascadeLayer? Layer { get; private set; }

    public StyleScope? Scope { get; private set; }

    public ContainerGroup? Containers { get; private set; }

    // Whether the rule is in "@starting-style", and only counts for the start of transitions on new
    // elements.
    public bool IsStartingStyle { get; private set; }

    public RulePlace(SelectorContext context)
    {
        Context = context;
    }

    public RulePlace WithContext(SelectorContext context)
    {
        var place = Clone();
        place.Context = context;
        return place;
    }

    public RulePlace WithLayer(CascadeLayer? layer)
    {
        var place = Clone();
        place.Layer = layer;
        return place;
    }

    public RulePlace WithScope(SelectorContext context, StyleScope scope)
    {
        var place = Clone();
        place.Context = context;
        place.Scope = scope;
        return place;
    }

    public RulePlace WithContainers(ContainerGroup containers)
    {
        var place = Clone();
        place.Containers = containers;
        return place;
    }

    public RulePlace WithStartingStyle()
    {
        var place = Clone();
        place.IsStartingStyle = true;
        return place;
    }

    private RulePlace Clone()
    {
        return (RulePlace)MemberwiseClone();
    }
}
