using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Backgrounds;

// The background of an element in several lines is a single strip, as if there was only one long
// line. Each part of the element shows the piece after that of the line before. An instance
// contains these places for all parts in a block, because an element can have thousands of them.
internal sealed class InlineStrips
{
    private readonly BoxFragment _block;

    // The length of all earlier parts of the same element, with the numbers of the items in the
    // block
    private readonly LayoutUnit[] _lengthsBefore;

    private readonly Dictionary<LayoutNode, LayoutUnit> _totals = [];

    public InlineStrips(BoxFragment block)
    {
        _block = block;
        _lengthsBefore = new LayoutUnit[block.Lines.Length];
        for (var i = 0; i < block.Lines.Length; i++)
        {
            var item = block.Lines[i];
            if (item.Box is not { IsInlineBox: true })
            {
                continue;
            }

            var length = GetLength(item.Rect);
            _lengthsBefore[i] = _totals.GetValueOrDefault(item.Node!);
            _totals[item.Node!] = _lengthsBefore[i] + length;
        }
    }

    // The place of the whole strip, if the part with this number is at a certain place.
    public PhysicalRect Find(int index, PhysicalRect rect)
    {
        var item = _block.Lines[index];
        var total = _totals[item.Node!];
        var distance = item.Style.Direction.IsRightToLeft
            ? total - _lengthsBefore[index] - GetLength(rect)
            : _lengthsBefore[index];
        return _block.Style.Direction.IsHorizontal
            ? new PhysicalRect(new PhysicalOffset(rect.Left - distance, rect.Top), new PhysicalSize(total, rect.Size.Height))
            : new PhysicalRect(new PhysicalOffset(rect.Left, rect.Top - distance), new PhysicalSize(rect.Size.Width, total));
    }

    private LayoutUnit GetLength(PhysicalRect rect)
    {
        return _block.Style.Direction.IsHorizontal
            ? rect.Size.Width
            : rect.Size.Height;
    }
}
