using System;
using HyperText.Css.Selectors;
using HyperText.Dom;

namespace HyperText.Style.Cascade;

// Declarations that apply to an element, together with everything that decides which of them wins.
internal readonly struct MatchedBlock : IEquatable<MatchedBlock>
{
    // The order of the changes that another position makes to the values of all others
    public const int FlipLayer = int.MaxValue;

    // The order of an "@position-try" rule among the layers. The change comes after it.
    public const int PositionLayer = FlipLayer - 1;

    // The order of a "style" attribute. It is above all layers of the style sheets.
    public const int InlineLayer = PositionLayer - 1;

    // The order of rules that do not belong to a layer.
    public const int NoLayer = InlineLayer - 1;

    // The distance of rules that do not belong to a scope. Every scope is closer.
    public const int NoScope = int.MaxValue;

    public StyleBlock Block { get; }

    public StyleOrigin Origin { get; }

    // How many shadow trees are around the one with the style sheet. Outer style sheets win, except
    // with "!important".
    public int TreeDepth { get; }

    // A later layer wins, except with "!important".
    public int Layer { get; }

    public CssSpecificity Specificity { get; }

    // The number of steps from the element to the root of the closest "@scope". A smaller number
    // wins.
    public int ScopeDistance { get; }

    // The place among all rules of the tree. A later one wins.
    public int Position { get; }

    // The document or shadow root with the style sheet, or null for the default ones and that of
    // the host. The names of functions relate to it.
    public ContainerNode? Tree { get; }

    public MatchedBlock(
        StyleBlock block,
        StyleOrigin origin,
        int treeDepth,
        int layer,
        CssSpecificity specificity,
        int scopeDistance,
        int position,
        ContainerNode? tree = null)
    {
        Tree = tree;
        Block = block;
        Origin = origin;
        TreeDepth = treeDepth;
        Layer = layer;
        Specificity = specificity;
        ScopeDistance = scopeDistance;
        Position = position;
    }

    // The result is positive if this block wins. It only compares declarations of the same
    // importance.
    public int Compare(in MatchedBlock other, bool isImportant)
    {
        if (Origin != other.Origin)
        {
            // The method "CompareTo" of an enum would create objects.
            return (Origin > other.Origin) == isImportant
                ? -1
                : 1;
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

    // Whether the usual declarations of this block lose because of their layer or their origin.
    // Those with "!important" are in reverse order, but a word such as "revert-layer" still relates
    // to this one.
    public bool IsInLowerLayer(in MatchedBlock other)
    {
        if (Origin != other.Origin)
        {
            return Origin < other.Origin;
        }

        return TreeDepth != other.TreeDepth
            ? TreeDepth > other.TreeDepth
            : Layer < other.Layer;
    }

    // The specificity does not matter here: blocks in the same order with the same layers have the
    // same result.
    public bool Equals(MatchedBlock other)
    {
        return Block == other.Block && Origin == other.Origin && TreeDepth == other.TreeDepth && Layer == other.Layer && Tree == other.Tree;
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
