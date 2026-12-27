using System;
using Std.Html.Css;

namespace Std.Html.Style.Cascade;

// The declarations of a block that have the same importance.
internal readonly struct CascadeLevel
{
    public MatchedBlock Block { get; }

    public bool IsImportant { get; }

    public CascadeLevel(MatchedBlock block, bool isImportant)
    {
        Block = block;
        IsImportant = isImportant;
    }

    // Whether these declarations still count after a word such as "revert-layer" in the other ones, which are above.
    public bool IsBelow(in CascadeLevel other, CssValueKeyword keyword)
    {
        switch (keyword)
        {
            case CssValueKeyword.Revert:
                // Old attributes have the same origin as the style sheets of the document here.
                var origin = other.Block.Origin is StyleOrigin.Author
                    ? StyleOrigin.LegacyAttribute
                    : other.Block.Origin;
                return Block.Origin < origin;
            case CssValueKeyword.RevertLayer:
                return Block.Origin != other.Block.Origin || Block.TreeDepth != other.Block.TreeDepth || Block.Layer != other.Block.Layer;
            case CssValueKeyword.RevertRule:
                return Block.Block != other.Block.Block;
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word does not relate to other declarations.");
        }
    }
}
