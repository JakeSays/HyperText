using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Style;

namespace HyperText.Editing.Carets;

// Where the caret is on the page
internal sealed class CaretPlace
{
    // The box with the line. All places are in pixels of the screen, from the corner of this box.
    public BoxFragment Box { get; }

    // The place of the box on the page. Transformed boxes count as if they were not.
    public PhysicalOffset BoxOffset { get; }

    // The number of the line in the list of the box, or -1 if the box does not contain any lines
    public int Line { get; }

    // The caret itself
    public PhysicalRect Rect { get; }

    // The style of the text beside the caret
    public ComputedStyle Style { get; }

    public bool IsRightToLeft { get; }

    // The text beside the caret, or null if there is none
    public LineItem? Text { get; }

    // The number of the character after the caret in the text of the box
    public int Character { get; }

    public PhysicalRect PageRect => Rect.Move(BoxOffset);

    // The whole line on the page
    public PhysicalRect LineRect => Line < 0
        ? new PhysicalRect(BoxOffset, Box.Size)
        : Box.Lines[Line].Rect.Move(BoxOffset);

    public CaretPlace(BoxFragment box, PhysicalOffset boxOffset, int line, PhysicalRect rect, ComputedStyle style, bool isRightToLeft)
    {
        Box = box;
        BoxOffset = boxOffset;
        Line = line;
        Rect = rect;
        Style = style;
        IsRightToLeft = isRightToLeft;
    }

    // The caret in a line. The item is the text or the box beside it.
    public CaretPlace(FragmentLink box, int line, PhysicalRect rect, LineItem item, int character, bool isRightToLeft)
        : this(box.Fragment, box.Offset, line, rect, item.Style, isRightToLeft)
    {
        Character = character;
        if (item.Kind is LineItemKind.Text)
        {
            Text = item;
        }
    }

    public bool IsSameLine(CaretPlace other)
    {
        return Box == other.Box && Line == other.Line;
    }
}
