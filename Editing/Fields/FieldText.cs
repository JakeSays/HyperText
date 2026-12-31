using System;
using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Carets;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;

namespace HyperText.Editing.Fields;

// The text of a text field on a finished page. The text is not in the document, so its positions
// are the numbers of characters before them.
internal sealed class FieldText
{
    private readonly FragmentLink _box;
    private readonly LayoutUnit _caretWidth;

    // The lines of the text, one after the other. A line break is a part of its own.
    private readonly List<Part> _parts = [];

    // The box around the lines
    public LayoutBlock Block { get; }

    private InlineContent Content => Block.InlineContent;

    private bool HasLines => !_box.Fragment.Lines.IsEmpty;

    // From the left to the right, even if the text goes in the other direction
    private CssWritingDirection LineDirection => Block.Style.Direction.LineDirection;

    // The width of the caret is in pixels of the screen.
    private FieldText(FragmentLink box, LayoutBlock block, float caretWidth)
    {
        _box = box;
        _caretWidth = LayoutUnit.FromPixels(caretWidth);
        Block = block;
        CollectParts();
    }

    // The result is null if the field is not on the page. The node is the box of the field.
    public static FieldText? Find(BoxFragment root, LayoutNode? node, float caretWidth)
    {
        var block = (node as LayoutBlock)?.Traits switch
        {
            TextFieldTraits field => field.Editor,
            TextAreaTraits area => area.Editor,
            _ => null,
        };
        return block is not null && CaretFinder.FindBox(root, block) is { } box
            ? new FieldText(box, block, caretWidth)
            : null;
    }

    // Whether an element is a field with a text that the user can type.
    public static bool IsTextField(Element element)
    {
        return element is TextAreaElement or InputElement
        {
            FieldKind: FieldKind.Text
                or FieldKind.Search
                or FieldKind.Telephone
                or FieldKind.Uri
                or FieldKind.MailAddress
                or FieldKind.Password
                or FieldKind.Number,
        };
    }

    // The characters in the block for a part of the text. Capital letters of a style sheet can have
    // another length than the letters that the user has typed.
    public TextRange FindCharacters(int start, int end)
    {
        return new TextRange(FindCharacter(start), FindCharacter(end));
    }

    public CaretPlace FindCaret(FieldPosition position)
    {
        CaretPlace? place = null;
        if (HasLines)
        {
            var finder = new LineCaretFinder(_box, Content, _caretWidth, GetCharacters);
            place = finder.Find(FindCharacter(position.Offset), position.IsLineEnd);
        }

        return place ?? LineCaretFinder.FindInEmptyBlock(_box, Block, _caretWidth);

        static TextRange? GetCharacters(LineItem item)
        {
            return item.Kind is LineItemKind.Text
                ? item.Characters
                : null;
        }
    }

    // The position that is closest to a point of the page
    public FieldPosition FindPosition(PhysicalOffset point)
    {
        var place = GetPlace(point);
        var line = -1;
        for (var i = 0; i < _box.Fragment.Lines.Length; i += _box.Fragment.Lines[i].DescendantCount + 1)
        {
            line = i;
            if (place.Block < GetRect(i).BlockEnd)
            {
                break;
            }
        }

        return line < 0
            ? default
            : FindInLine(line, place.Inline);
    }

    // The start or the end of the line with a position
    public FieldPosition FindLineEdge(FieldPosition position, bool isEnd)
    {
        if (FindCaret(position) is not { Line: >= 0 and var line })
        {
            return default;
        }

        var characters = FindLineCharacters(line);
        return isEnd
            ? new FieldPosition(FindOffset(characters.End), true)
            : new FieldPosition(FindOffset(characters.Start));
    }

    // Moves a position up or down by some lines. The place is that in the direction of the line
    // where the movement started, or null at first. The result is null if the text does not have so
    // many lines.
    public FieldPosition? MoveLines(FieldPosition position, int distance, ref LayoutUnit? place)
    {
        var caret = FindCaret(position);
        if (caret.Line < 0)
        {
            return null;
        }

        var lines = new List<int>();
        for (var i = 0; i < _box.Fragment.Lines.Length; i += _box.Fragment.Lines[i].DescendantCount + 1)
        {
            lines.Add(i);
        }

        place ??= GetPlace(caret.PageRect.Offset).Inline;
        var index = lines.IndexOf(caret.Line) + distance;
        return index >= 0 && index < lines.Count
            ? FindInLine(lines[index], place.Value)
            : null;
    }

    // How many lines are visible at once, for the keys that move by a page
    public int CountVisibleLines(LayoutUnit visibleLength)
    {
        var lineLength = HasLines
            ? GetRect(0).Size.Block
            : LayoutUnit.Zero;
        return lineLength > LayoutUnit.Zero
            ? int.Max(1, (int)(visibleLength.ToDouble() / lineLength.ToDouble()))
            : 1;
    }

    private void CollectParts()
    {
        if (!HasLines)
        {
            return;
        }

        var offset = 0;
        foreach (var child in Block.Children)
        {
            if (child is not LayoutText text)
            {
                continue;
            }

            var start = int.MaxValue;
            var end = 0;
            foreach (var item in Content.Items)
            {
                if (item.Node == text)
                {
                    start = int.Min(start, item.Start);
                    end = int.Max(end, item.End);
                }
            }

            if (start < end)
            {
                var origins = TextTransformer.FindOrigins(text, Content.Text[start..end]);
                _parts.Add(new Part(offset, text.Text.Length, new TextRange(start, end), origins));
            }

            offset += text.Text.Length;
        }
    }

    private int FindCharacter(int offset)
    {
        foreach (var part in _parts)
        {
            if (offset > part.Offset + part.Length)
            {
                continue;
            }

            var position = int.Max(0, offset - part.Offset);
            return part.Origins is null
                ? part.Characters.Start + position
                : part.Characters.Start + Array.FindIndex(part.Origins, origin => origin >= position);
        }

        return _parts.Count == 0
            ? 0
            : _parts[^1].Characters.End;
    }

    private int FindOffset(int character)
    {
        foreach (var part in _parts)
        {
            if (character > part.Characters.End)
            {
                continue;
            }

            var position = int.Max(0, character - part.Characters.Start);
            if (part.Origins is not null)
            {
                position = part.Origins[position];
            }

            return part.Offset + position;
        }

        return _parts.Count == 0
            ? 0
            : _parts[^1].Offset + _parts[^1].Length;
    }

    // The place in the direction of the lines and across them
    private LogicalOffset GetPlace(PhysicalOffset point)
    {
        return LineDirection.ToLogical(new PhysicalRect(point - _box.Offset, PositionFinder.Pixel), _box.Fragment.Size).Offset;
    }

    private LogicalRect GetRect(int index)
    {
        return LineDirection.ToLogical(_box.Fragment.Lines[index].Rect, _box.Fragment.Size);
    }

    // The characters of a line. The break at its end does not count.
    private TextRange FindLineCharacters(int line)
    {
        var lines = _box.Fragment.Lines;
        var start = int.MaxValue;
        var end = 0;
        for (var i = line + 1; i <= line + lines[line].DescendantCount; i++)
        {
            if (lines[i].Kind is not LineItemKind.Text)
            {
                continue;
            }

            var itemEnd = lines[i].IsLineBreak
                ? lines[i].Characters.Start
                : lines[i].Characters.End;
            start = int.Min(start, lines[i].Characters.Start);
            end = int.Max(end, itemEnd);
        }

        return start == int.MaxValue
            ? default
            : new TextRange(start, int.Max(start, end));
    }

    private FieldPosition FindInLine(int line, LayoutUnit place)
    {
        var lines = _box.Fragment.Lines;
        var closest = -1;
        var shortestDistance = LayoutUnit.Maximum;
        for (var i = line + 1; i <= line + lines[line].DescendantCount; i++)
        {
            if (lines[i] is not { Kind: LineItemKind.Text, IsLineBreak: false })
            {
                continue;
            }

            var rect = GetRect(i);
            var distance = LayoutUnit.Max(rect.Offset.Inline - place, place - rect.InlineEnd).ClampNegativeToZero();
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closest = i;
            }
        }

        var characters = FindLineCharacters(line);
        if (closest < 0 || lines[closest].Shape is not { } shape)
        {
            return new FieldPosition(FindOffset(characters.Start));
        }

        var character = shape.FindNearestCaret((place - GetRect(closest).Offset.Inline).ToSingle(), Content.Text);
        return new FieldPosition(FindOffset(character), character == characters.End && character > characters.Start);
    }

    // The text of a paragraph, or a line break
    private sealed class Part
    {
        // The number of characters before it
        public int Offset { get; }

        public int Length { get; }

        public TextRange Characters { get; }

        // For each character in the block the one that the user has typed, or null if both have the
        // same number
        public int[]? Origins { get; }

        public Part(int offset, int length, TextRange characters, int[]? origins)
        {
            Offset = offset;
            Length = length;
            Characters = characters;
            Origins = origins;
        }
    }
}
