using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Rules;
using HyperText.Css.Selectors;
using HyperText.Style.Cascade;

namespace HyperText.Style.Rules;

// An "@page" rule with its weight in the cascade
internal sealed class PageRule
{
    private readonly CssPageRule _rule;
    private readonly ImmutableArray<KeyValuePair<string, StyleBlock>> _marginBlocks;

    // The declarations for the page itself
    public StyleBlock Block { get; }

    public int Layer { get; }

    // A name counts more than ":first", and this one more than ":left" and ":right".
    public CssSpecificity Specificity { get; }

    public PageRule(CssPageRule rule, int layer)
    {
        _rule = rule;
        Layer = layer;
        Block = new StyleBlock(rule.Declarations);
        var specificity = rule.Position switch
        {
            CssPagePosition.All => CssSpecificity.Zero,
            CssPagePosition.First => CssSpecificity.Class,
            CssPagePosition.Left or CssPagePosition.Right => CssSpecificity.Type,
            _ => throw new InvalidOperationException("The position is not defined."),
        };
        Specificity = rule.Name is null
            ? specificity
            : specificity + CssSpecificity.Id;
        var marginBlocks = ImmutableArray.CreateBuilder<KeyValuePair<string, StyleBlock>>(rule.Margins.Length);
        foreach (var margin in rule.Margins)
        {
            marginBlocks.Add(new KeyValuePair<string, StyleBlock>(margin.Name, new StyleBlock(margin.Declarations)));
        }

        _marginBlocks = marginBlocks.MoveToImmutable();
    }

    public bool Matches(string? pageName, bool isFirst, bool isLeft)
    {
        if (_rule.Name is not null && _rule.Name != pageName)
        {
            return false;
        }

        return _rule.Position switch
        {
            CssPagePosition.All => true,
            CssPagePosition.First => isFirst,
            CssPagePosition.Left => isLeft,
            CssPagePosition.Right => !isLeft,
            _ => throw new InvalidOperationException("The position is not defined."),
        };
    }

    // The declarations for one of the boxes in the margins, such as "top-left"
    public List<StyleBlock> FindMarginBlocks(string name)
    {
        var blocks = new List<StyleBlock>();
        foreach (var block in _marginBlocks)
        {
            if (block.Key == name)
            {
                blocks.Add(block.Value);
            }
        }

        return blocks;
    }
}
