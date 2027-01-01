using HyperText.Editing.Fields;
using HyperText.Layout.Positions;

namespace HyperText.Ui.Common.Fields;

// A selection that the user makes with the mouse in a text field. After a double click, it grows by
// whole words.
internal sealed class FieldDrag
{
    private readonly FieldEditor _editor;
    private readonly FieldPosition _start;
    private readonly TextUnit _unit;

    // The number of clicks decides about the unit.
    public FieldDrag(FieldEditor editor, FieldPosition start, int clickCount)
    {
        const int WordClicks = 2;
        _editor = editor;
        _start = start;
        _unit = clickCount switch
        {
            <= 1 => TextUnit.Letter,
            WordClicks => TextUnit.Word,
            _ => TextUnit.Paragraph,
        };
    }

    // Selects everything from the start to the position of the mouse.
    public void Select(FieldPosition position)
    {
        _editor.Select(_start, position, _unit);
    }
}
