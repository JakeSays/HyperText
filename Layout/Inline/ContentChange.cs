using System;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// The part of a text that differs from the text of an earlier layout. Everything before and after it has the same glyphs, elements and
// boxes.
internal readonly struct ContentChange
{
    // The first character that can be different
    public int Start { get; }

    // The first character after the change, in the old text
    public int OldEnd { get; }

    // How far the characters after the change have moved
    public int TextDistance { get; }

    // The same for the numbers of the items
    public int ItemDistance { get; }

    private ContentChange(int start, int oldEnd, int textDistance, int itemDistance)
    {
        Start = start;
        OldEnd = oldEnd;
        TextDistance = textDistance;
        ItemDistance = itemDistance;
    }

    public static ContentChange Find(InlineContent oldContent, InlineContent newContent)
    {
        var textDistance = newContent.Text.Length - oldContent.Text.Length;
        var itemDistance = newContent.Items.Count - oldContent.Items.Count;
        var start = int.Min(FindStart(oldContent, newContent), oldContent.Text.AsSpan().CommonPrefixLength(newContent.Text));
        var oldEnd = int.Max(FindOldEnd(oldContent, newContent, textDistance), oldContent.Text.Length - CountEqualCharactersAtEnd(oldContent.Text, newContent.Text));
        return new ContentChange(start, oldEnd, textDistance, itemDistance);
    }

    private static int FindStart(InlineContent oldContent, InlineContent newContent)
    {
        var oldItems = oldContent.Items;
        var newItems = newContent.Items;
        var count = int.Min(oldItems.Count, newItems.Count);
        for (var i = 0; i < count; i++)
        {
            var oldItem = oldItems[i];
            var newItem = newItems[i];
            if (AreEqual(oldItem, newItem, 0))
            {
                continue;
            }

            return AreParts(oldItem, newItem) && oldItem.Start == newItem.Start
                ? oldItem.Start + oldItem.Shape!.CountEqualCharacters(newItem.Shape!, false)
                : int.Min(oldItem.Start, newItem.Start);
        }

        return int.Min(oldContent.Text.Length, newContent.Text.Length);
    }

    private static int FindOldEnd(InlineContent oldContent, InlineContent newContent, int textDistance)
    {
        var oldItems = oldContent.Items;
        var newItems = newContent.Items;
        var count = int.Min(oldItems.Count, newItems.Count);
        for (var i = 1; i <= count; i++)
        {
            var oldItem = oldItems[^i];
            var newItem = newItems[^i];
            if (AreEqual(oldItem, newItem, textDistance))
            {
                continue;
            }

            return AreParts(oldItem, newItem) && oldItem.End + textDistance == newItem.End
                ? oldItem.End - oldItem.Shape!.CountEqualCharacters(newItem.Shape!, true)
                : oldItem.End;
        }

        return count < oldItems.Count
            ? oldItems[^(count + 1)].End
            : 0;
    }

    private static int CountEqualCharactersAtEnd(string first, string second)
    {
        var maximum = int.Min(first.Length, second.Length);
        var count = 0;
        while (count < maximum && first[^(count + 1)] == second[^(count + 1)])
        {
            count++;
        }

        return count;
    }

    private static bool AreEqual(InlineItem oldItem, InlineItem newItem, int distance)
    {
        return AreSimilar(oldItem, newItem)
            && oldItem.Start + distance == newItem.Start
            && oldItem.End + distance == newItem.End
            && oldItem.EndCollapse == newItem.EndCollapse
            && oldItem.IsGeneratedBreak == newItem.IsGeneratedBreak
            && oldItem.IsEmpty == newItem.IsEmpty
            && oldItem.NeedsFragment == newItem.NeedsFragment
            && HaveSameGlyphs(oldItem.Shape, newItem.Shape);
    }

    // Whether both items stand for the same text with a change somewhere in it.
    private static bool AreParts(InlineItem oldItem, InlineItem newItem)
    {
        return AreSimilar(oldItem, newItem) && oldItem.Shape is not null && newItem.Shape is not null;
    }

    private static bool AreSimilar(InlineItem oldItem, InlineItem newItem)
    {
        return oldItem.Node == newItem.Node
            && oldItem.Kind == newItem.Kind
            && oldItem.TextKind == newItem.TextKind
            && oldItem.BidiLevel == newItem.BidiLevel;
    }

    private static bool HaveSameGlyphs(ShapedText? oldShape, ShapedText? newShape)
    {
        if (oldShape is null || newShape is null)
        {
            return oldShape == newShape;
        }

        return oldShape.HasSameGlyphs(newShape)
            || (oldShape.Length == newShape.Length && oldShape.CountEqualCharacters(newShape, false) == oldShape.Length);
    }
}
