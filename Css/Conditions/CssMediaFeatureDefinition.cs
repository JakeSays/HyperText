using System.Collections.Immutable;

namespace HyperText.Css.Conditions;

// What the parser has to know about a feature.
internal sealed class CssMediaFeatureDefinition
{
    public CssMediaFeature Feature { get; }

    public string Name { get; }

    public CssMediaFeatureKind Kind { get; }

    public CssFeatureScopes Scopes { get; }

    // The names with "min-" and "max-". Only features with a range of values have them.
    public string? MinimumName { get; }

    public string? MaximumName { get; }

    // The valid words, if the value is one.
    public ImmutableArray<CssValueKeyword> Keywords { get; }

    // For a feature that is a keyword.
    public CssMediaFeatureDefinition(CssMediaFeature feature, string name, CssFeatureScopes scopes, params ImmutableArray<CssValueKeyword> keywords)
    {
        Feature = feature;
        Name = name;
        Kind = CssMediaFeatureKind.Keyword;
        Scopes = scopes;
        Keywords = keywords;
    }

    public CssMediaFeatureDefinition(
        CssMediaFeature feature,
        string name,
        CssFeatureScopes scopes,
        CssMediaFeatureKind kind,
        string? minimumName = null,
        string? maximumName = null)
    {
        Feature = feature;
        Name = name;
        Kind = kind;
        Scopes = scopes;
        MinimumName = minimumName;
        MaximumName = maximumName;
        Keywords = [];
    }
}
