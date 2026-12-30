using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;

namespace HyperText.Layout.Columns;

// A column behind the last one, for an absolute box that is not in one of the others.
internal static class EmptyColumn
{
    public static BoxFragment Create(LayoutBlock content, BoxFragment previousColumn)
    {
        var direction = content.Style.Direction;
        var size = previousColumn.GetSize(direction);
        var builder = new ConstraintSpaceBuilder(direction, true)
        {
            AvailableSize = size,
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
        };
        var space = builder.Build();
        space.IsAnonymous = true;
        space.Fragmentainer = new FragmentainerSpace(FragmentainerKind.Column, size.Block);
        var token = BlockBreakToken.CreateEnd(content, previousColumn.Part!.PreviousBlockSize + size.Block);
        return content.LayoutPage(space, token).Box;
    }
}
