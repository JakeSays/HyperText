using HyperText.Dom;
using HyperText.Layout.Positions;

namespace HyperText.Ui.Common.Html;

// A selection that the user makes with the mouse. After a double click, it grows by whole words.
internal sealed class SelectionDrag
{
    private readonly TextUnit _unit;

    // The word or paragraph at the start stays selected, whether the mouse moves forward or
    // backward. This range follows changes of the document.
    private readonly DomRange _start;

    private SelectionDrag(TextUnit unit, PositionRange start)
    {
        _unit = unit;
        _start = start.Start.Node.Document.CreateRange();
        _start.SetStart(start.Start.Node, start.Start.Offset);
        _start.SetEnd(start.End.Node, start.End.Offset);
    }

    // The number of clicks decides about the unit.
    public static SelectionDrag Create(PageText text, DomPosition position, int clickCount)
    {
        const int WordClicks = 2;
        var unit = clickCount switch
        {
            < WordClicks => TextUnit.Letter,
            WordClicks => TextUnit.Word,
            > WordClicks => TextUnit.Paragraph,
        };
        return new SelectionDrag(unit, FindRange(text, position, unit));
    }

    // Continues an existing selection, for example after a click while Shift is down.
    public static SelectionDrag Continue(DomPosition anchor)
    {
        return new SelectionDrag(TextUnit.Letter, UndividedContent.Expand(new PositionRange(anchor, anchor)));
    }

    private static PositionRange FindRange(PageText text, DomPosition position, TextUnit unit)
    {
        return UndividedContent.Expand(text.FindUnit(position, unit) ?? new PositionRange(position, position));
    }

    // Selects the word at the start together with the spaces after it.
    public void SelectWithSpaces(PageText text)
    {
        var end = text.SkipSpaces(_start.End);
        text.Document.Selection.SetBaseAndExtent(_start.Start.Node, _start.Start.Offset, end.Node, end.Offset);
    }

    // Selects everything from the start to the position of the mouse.
    public void Select(PageText text, DomPosition position)
    {
        var target = FindRange(text, position, _unit);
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
