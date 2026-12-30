using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads conditions such as "(width > 100px) and (hover)".
internal sealed class CssMediaConditionParser : CssConditionParser
{
    private readonly CssFeatureParser _features;

    public CssMediaConditionParser(CssTokenStream stream, CssParserContext context)
        : base(stream, context)
    {
        _features = new CssFeatureParser(stream, context);
    }

    // Reads a feature that does not have parentheses.
    public CssCondition? ReadFeature()
    {
        return _features.Read(CssFeatureScopes.Media);
    }

    protected override CssCondition? ReadLeaf()
    {
        return ReadFeature();
    }

    protected override CssCondition? ReadFunction()
    {
        return null;
    }
}
