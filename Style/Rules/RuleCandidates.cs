using System.Collections.Immutable;

namespace HyperText.Style.Rules;

// The rules whose last compound can match an element with a certain name and certain attributes.
internal sealed class RuleCandidates
{
    public static readonly RuleCandidates None = new([], []);

    // The rules for the element itself
    public ImmutableArray<StyleRule> ElementRules { get; }

    // The rules for parts of the element, such as "::before"
    public ImmutableArray<StyleRule> PartRules { get; }

    public RuleCandidates(ImmutableArray<StyleRule> elementRules, ImmutableArray<StyleRule> partRules)
    {
        ElementRules = elementRules;
        PartRules = partRules;
    }
}
