using HyperText.Css.Syntax;

namespace HyperText.Css.Conditions;

// Reads the content of the functions that test a container, such as "style((--a: 1) or (--b))".
internal sealed class CssFunctionConditionParser : CssConditionParser
{
    private readonly CssFeatureParser _features;

    // Custom properties do not belong to one of the other scopes.
    private readonly CssFeatureScopes _scope;

    public CssFunctionConditionParser(CssTokenStream stream, CssParserContext context, CssFeatureScopes scope)
        : base(stream, context)
    {
        _features = new CssFeatureParser(stream, context);
        _scope = scope;
    }

    // Reads the whole function. A single test does not need parentheses of its own. Also reports
    // whether something follows a valid condition.
    public CssCondition? ReadContent(string name, out bool hasRest)
    {
        using var block = Stream.EnterBlock();
        Stream.SkipWhiteSpace();
        var start = Stream.Position;
        var condition = ReadLeaf();
        if (condition is null)
        {
            Stream.Restore(start);
            condition = Read();
        }

        hasRest = condition is not null && !Stream.IsAtEnd;
        return condition is null || hasRest
            ? null
            : new CssNestedCondition(name, condition);
    }

    protected override CssCondition? ReadLeaf()
    {
        return _scope is CssFeatureScopes.None
            ? _features.ReadStyle()
            : _features.Read(_scope);
    }

    protected override CssCondition? ReadFunction()
    {
        return null;
    }
}
