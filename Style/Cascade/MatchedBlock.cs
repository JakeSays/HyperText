using System;
using Std.Html.Css.Selectors;

namespace Std.Html.Style.Cascade;

// Declarations that apply to an element, together with everything that decides which of them wins.
internal readonly struct MatchedBlock : IEquatable<MatchedBlock>
{
    // The order of a "style" attribute among the layers. It is above all of them.
    public const int InlineLayer = int.MaxValue;

    // The order of rules that do not belong to a layer.
    public const int NoLayer = int.MaxValue - 1;

    // The distance of rules that do not belong to a scope. Every scope is closer.
    public const int NoScope = int.MaxValue;

    public StyleBlock Block { get; }

    public StyleOrigin Origin { get; }

    // How many shadow trees are around the one with the style sheet. Outer style sheets win, except with "!important".
    public int TreeDepth { get; }

    // A later layer wins, except with "!important".
    public int Layer { get; }

    public CssSpecificity Specificity { get; }

    // The number of steps from the element to the root of the closest "@scope". A smaller number wins.
    public int ScopeDistance { get; }

    // The place among all rules of the tree. A later one wins.
    public int Position { get; }

    public MatchedBlock(StyleBlock block, StyleOrigin origin, int treeDepth, int layer, CssSpecificity specificity, int scopeDistance, int position)
    {
        Block = block;
        Origin = origin;
        TreeDepth = treeDepth;
        Layer = layer;
        Specificity = specificity;
        ScopeDistance = scopeDistance;
        Position = position;
    }

    // The result is positive if this block wins. It only compares declarations of the same importance.
    public int Compare(in MatchedBlock other, bool isImportant)
    {
        if (Origin != other.Origin)
        {
            return isImportant
                ? other.Origin.CompareTo(Origin)
                : Origin.CompareTo(other.Origin);
        }

        if (TreeDepth != other.TreeDepth)
        {
            return isImportant
                ? TreeDepth.CompareTo(other.TreeDepth)
                : other.TreeDepth.CompareTo(TreeDepth);
        }

        if (Layer != other.Layer)
        {
            // A "style" attribute wins in both cases.
            var isReversed = isImportant && Layer is not InlineLayer && other.Layer is not InlineLayer;
            return isReversed
                ? other.Layer.CompareTo(Layer)
                : Layer.CompareTo(other.Layer);
        }

        var specificity = Specificity.CompareTo(other.Specificity);
        if (specificity != 0)
        {
            return specificity;
        }

        return ScopeDistance != other.ScopeDistance
            ? other.ScopeDistance.CompareTo(ScopeDistance)
            : Position.CompareTo(other.Position);
    }

    // The specificity does not matter here: blocks in the same order with the same layers have the same result.
    public bool Equals(MatchedBlock other)
    {
        return Block == other.Block && Origin == other.Origin && TreeDepth == other.TreeDepth && Layer == other.Layer;
    }

    public override bool Equals(object? obj)
    {
        return obj is MatchedBlock other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Block, Origin, TreeDepth, Layer);
    }

    public static bool operator ==(MatchedBlock left, MatchedBlock right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(MatchedBlock left, MatchedBlock right)
    {
        return !left.Equals(right);
    }
}
