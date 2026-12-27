using System;
using Std.Html.Dom;
using Std.Html.Layout.Positions;

namespace Std.Html.Controls.Messages;

// A selection that the user makes with the mouse. After a double click, it grows by whole words.
internal sealed class SelectionDrag
{
    private readonly TextUnit _unit;

    // The word or paragraph at the start stays selected, whether the mouse moves forward or backward.
    private readonly PositionRange _start;

    private SelectionDrag(TextUnit unit, PositionRange start)
    {
        _unit = unit;
        _start = start;
    }

    // The number of clicks decides about the unit.
    public static SelectionDrag Create(PageText text, DomPosition position, int clickCount)
    {
        const int WordClicks = 2;
        const int ParagraphClicks = 3;
        var unit = Math.Clamp(clickCount, 1, ParagraphClicks) switch
        {
            WordClicks => TextUnit.Word,
            ParagraphClicks => TextUnit.Paragraph,
            _ => TextUnit.Letter,
        };
        return new SelectionDrag(unit, text.FindUnit(position, unit) ?? new PositionRange(position, position));
    }

    // Continues an existing selection, for example after a click while Shift is down.
    public static SelectionDrag Continue(DomPosition anchor)
    {
        return new SelectionDrag(TextUnit.Letter, new PositionRange(anchor, anchor));
    }

    // Selects everything from the start to the position of the mouse.
    public void Select(PageText text, DomPosition position)
    {
        var target = text.FindUnit(position, _unit) ?? new PositionRange(position, position);
        var isBackward = !text.AreInOrder(_start.Start, target.Start);
        var anchor = isBackward
            ? _start.End
            : _start.Start;
        var forwardFocus = text.AreInOrder(target.End, _start.End)
            ? _start.End
            : target.End;
        var focus = isBackward
            ? target.Start
            : forwardFocus;
        text.Document.Selection.SetBaseAndExtent(anchor.Node, anchor.Offset, focus.Node, focus.Offset);
    }
}
