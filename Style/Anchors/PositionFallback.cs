using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Dom;

namespace HyperText.Style.Anchors;

// Another position for a box that does not fit into its container at the first one
internal sealed class PositionFallback : IEquatable<PositionFallback>
{
    // The name of an "@position-try" rule, or null
    public string? Name { get; }

    // The shadow root with the style sheet that contains the name, or null for the document
    public ShadowRoot? Tree { get; }

    // The words that change the first position, such as "flip-block"
    public ImmutableArray<CssValueKeyword> Changes { get; }

    // The value of the property "position-area", or null if it stays the same.
    public CssValue? Area { get; }

    private PositionFallback(string? name, ShadowRoot? tree, ImmutableArray<CssValueKeyword> changes, CssValue? area)
    {
        Name = name;
        Tree = tree;
        Changes = changes;
        Area = area;
    }

    // Reads the property "position-try-fallbacks".
    public static ImmutableArray<PositionFallback> Create(ComputedStyle style)
    {
        var value = style.Rare.PositionTryFallbacks;
        var tree = style.AnchorTrees.Fallbacks;
        switch (value)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial }:
                return [];
            case CssListValue { Separator: CssListSeparator.Comma, Values: var values }:
                var fallbacks = ImmutableArray.CreateBuilder<PositionFallback>(values.Length);
                foreach (var item in values)
                {
                    fallbacks.Add(Create(item, tree));
                }

                return fallbacks.MoveToImmutable();
            default:
                return [Create(value, tree)];
        }
    }

    // Reads one position. In a condition of "@container", a word can also be "any".
    public static PositionFallback Create(CssValue value, ShadowRoot? tree)
    {
        if (value is not CssListValue list)
        {
            return new PositionFallback(null, null, [], value);
        }

        string? name = null;
        var changes = ImmutableArray.CreateBuilder<CssValueKeyword>();
        foreach (var item in list.Values)
        {
            switch (item)
            {
                case CssIdentifierValue identifier:
                    name = identifier.Name;
                    break;
                case CssKeywordValue word:
                    changes.Add(word.Keyword);
                    break;
            }
        }

        return new PositionFallback(name, tree, changes.DrainToImmutable(), null);
    }

    // Whether this is the position of a condition such as "fallback: flip-block". The directions
    // are those of the container and of the box itself. The tree of a name does not matter.
    public bool Matches(PositionFallback condition, CssWritingDirection container, CssWritingDirection self)
    {
        if (Area is not null && condition.Area is not null)
        {
            return PositionArea.Create(Area, container, self).Matches(condition.Area, container, self);
        }

        return Area is null && condition.Area is null && Name == condition.Name && Changes.SequenceEqual(condition.Changes);
    }

    public bool Equals(PositionFallback? other)
    {
        return other is not null
            && Name == other.Name
            && Tree == other.Tree
            && Changes.SequenceEqual(other.Changes)
            && HasSameArea(other);
    }

    private bool HasSameArea(PositionFallback other)
    {
        return Area is null
            ? other.Area is null
            : other.Area is not null && CssValue.AreEqual(Area, other.Area);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as PositionFallback);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Name, Tree, Changes.Length, Area is null);
    }

    // The direction is that of the container.
    public PositionFlip FindFlip(bool isHorizontal)
    {
        var flip = default(PositionFlip);
        foreach (var change in Changes)
        {
            flip = flip.Add(change, isHorizontal);
        }

        return flip;
    }
}
