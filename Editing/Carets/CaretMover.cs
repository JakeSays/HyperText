using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Carets;

// Moves the caret with the keyboard.
internal sealed class CaretMover
{
    private readonly ContentTree _tree;
    private readonly ParagraphFinder _paragraphs;
    private readonly BoxFragment _root;
    private readonly CaretFinder _finder;

    public CaretMover(ContentTree tree, BoxFragment root, CaretFinder finder)
    {
        _tree = tree;
        _paragraphs = new ParagraphFinder(tree);
        _root = root;
        _finder = finder;
    }

    // The new place of the caret. If the user moves up and down several times, the horizontal place
    // stays the same, also after a short line. It is null at the beginning. The height is that of
    // the visible part.
    public CaretPosition Move(CaretPosition caret, CaretMovement movement, LayoutUnit visibleHeight, ref LayoutUnit? horizontalPlace)
    {
        if (movement is CaretMovement.LineUp or CaretMovement.LineDown or CaretMovement.PageUp or CaretMovement.PageDown)
        {
            if (_finder.Find(caret) is not { } place)
            {
                return caret;
            }

            horizontalPlace ??= place.PageRect.Left;
            return movement switch
            {
                CaretMovement.LineUp => MoveLine(caret, place, horizontalPlace.Value, false),
                CaretMovement.LineDown => MoveLine(caret, place, horizontalPlace.Value, true),
                CaretMovement.PageUp => MovePage(caret, place, horizontalPlace.Value, LayoutUnit.Zero - visibleHeight),
                CaretMovement.PageDown => MovePage(caret, place, horizontalPlace.Value, visibleHeight),
                _ => throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement is not defined."),
            };
        }

        horizontalPlace = null;
        switch (movement)
        {
            case CaretMovement.PreviousLetter:
                return MoveInText(caret, false, static (text, index) => Graphemes.FindPrevious(text, index));
            case CaretMovement.NextLetter:
                return MoveInText(caret, true, static (text, index) => Graphemes.FindNext(text, index));
            case CaretMovement.PreviousWord:
                return MoveInText(caret, false, static (text, index) => TextWords.FindStart(text, index));
            case CaretMovement.NextWord:
                return OperatingSystem.IsWindows()
                    ? MoveInText(caret, true, TextWords.FindNextStart)
                    : MoveInText(caret, true, TextWords.FindEnd);
            case CaretMovement.LineStart:
                return MoveInLine(caret, false);
            case CaretMovement.LineEnd:
                return MoveInLine(caret, true);
            case CaretMovement.PreviousParagraph:
                return MoveParagraph(caret, false);
            case CaretMovement.NextParagraph:
                return MoveParagraph(caret, true);
            case CaretMovement.DocumentStart:
                return _paragraphs.FindFirst() is { } first
                    ? new CaretPosition(FindEnd(first, true))
                    : caret;
            case CaretMovement.DocumentEnd:
                return _paragraphs.FindLast() is { } last
                    ? new CaretPosition(FindEnd(last, false))
                    : caret;
            case CaretMovement.LineUp:
            case CaretMovement.LineDown:
            case CaretMovement.PageUp:
            case CaretMovement.PageDown:
            default:
                throw new ArgumentOutOfRangeException(nameof(movement), movement, "The movement is not defined.");
        }
    }

    // The place of a position in the usual form. Many positions are the same place on the screen.
    public DomPosition Normalize(DomPosition position)
    {
        if (FindParagraph(position) is not { } paragraph)
        {
            return position;
        }

        var text = new VisibleText(_tree, paragraph);
        return text.FindPosition(text.FindIndex(position));
    }

    // If all of the content is hidden, for example, a click leads to a position beside it.
    private Paragraph? FindParagraph(DomPosition position)
    {
        return _tree.Root.Contains(position.Node)
            ? _paragraphs.FindVisible(position)
            : null;
    }

    private DomPosition FindEnd(Paragraph paragraph, bool isStart)
    {
        var text = new VisibleText(_tree, paragraph);
        var index = isStart
            ? 0
            : text.Characters.Length;
        return text.FindPosition(index);
    }

    private CaretPosition MoveInText(CaretPosition caret, bool isForward, Func<string, int, int> findIndex)
    {
        if (FindParagraph(caret.Position) is not { } paragraph)
        {
            return caret;
        }

        var text = new VisibleText(_tree, paragraph);
        var index = text.FindIndex(caret.Position);
        var isAtEdge = isForward
            ? index == text.Characters.Length
            : index == 0;
        if (!isAtEdge)
        {
            return new CaretPosition(text.FindPosition(findIndex(text.Characters, index)));
        }

        var neighbor = isForward
            ? _paragraphs.FindNext(paragraph)
            : _paragraphs.FindPrevious(paragraph);
        return neighbor is null
            ? caret
            : new CaretPosition(FindEnd(neighbor, isForward));
    }

    private CaretPosition MoveInLine(CaretPosition caret, bool isEnd)
    {
        if (_finder.Find(caret) is not { Line: >= 0 } place)
        {
            return caret;
        }

        var line = new LinePositionFinder(place.Box, place.Line);
        var position = isEnd
            ? line.FindEnd()
            : line.FindStart();
        return position is { } found
            ? new CaretPosition(Normalize(found), isEnd)
            : caret;
    }

    private CaretPosition MoveParagraph(CaretPosition caret, bool isForward)
    {
        if (FindParagraph(caret.Position) is not { } paragraph)
        {
            return caret;
        }

        var text = new VisibleText(_tree, paragraph);
        var isAtEdge = isForward
            ? text.FindIndex(caret.Position) == text.Characters.Length
            : text.FindIndex(caret.Position) == 0;
        if (!isAtEdge)
        {
            return new CaretPosition(FindEnd(paragraph, !isForward));
        }

        var neighbor = isForward
            ? _paragraphs.FindNext(paragraph)
            : _paragraphs.FindPrevious(paragraph);
        return neighbor is null
            ? caret
            : new CaretPosition(FindEnd(neighbor, !isForward));
    }

    // Looks at the middle of each line below or above, because the closest one can be beside the
    // current line, for example in another cell of a table.
    private CaretPosition MoveLine(CaretPosition caret, CaretPlace place, LayoutUnit horizontalPlace, bool isDown)
    {
        var current = GetMiddle(place.LineRect);
        foreach (var height in FindLineMiddles(current, isDown))
        {
            if (FindInPage(new PhysicalOffset(horizontalPlace, height)) is not { } position || _finder.Find(position) is not { } newPlace)
            {
                continue;
            }

            var middle = GetMiddle(newPlace.LineRect);
            var isRightDirection = isDown
                ? middle > current
                : middle < current;
            if (isRightDirection && !newPlace.IsSameLine(place))
            {
                return position;
            }
        }

        // In the first and the last line, the caret moves to the end.
        var paragraph = isDown
            ? _paragraphs.FindLast()
            : _paragraphs.FindFirst();
        return paragraph is null
            ? caret
            : new CaretPosition(FindEnd(paragraph, !isDown));
    }

    private CaretPosition MovePage(CaretPosition caret, CaretPlace place, LayoutUnit horizontalPlace, LayoutUnit distance)
    {
        var isDown = distance > LayoutUnit.Zero;
        var height = GetMiddle(place.LineRect) + distance;
        if (height > LayoutUnit.Zero && FindInPage(new PhysicalOffset(horizontalPlace, height)) is { } position)
        {
            var hasMoved = _finder.Find(position) is { } newPlace && !newPlace.IsSameLine(place);
            if (hasMoved)
            {
                return position;
            }
        }

        var paragraph = isDown
            ? _paragraphs.FindLast()
            : _paragraphs.FindFirst();
        return paragraph is null
            ? caret
            : new CaretPosition(FindEnd(paragraph, !isDown));
    }

    // The caret position that is closest to a point of the page
    public CaretPosition? FindInPage(PhysicalOffset point)
    {
        if (PositionFinder.Find(_root, point) is not { } position || !_tree.Root.Contains(position.Node))
        {
            return null;
        }

        return CreatePosition(position, point);
    }

    // At the end of a wrapped line, the point decides which of the two lines the caret is in.
    public CaretPosition CreatePosition(DomPosition position, PhysicalOffset point)
    {
        var start = new CaretPosition(Normalize(position));
        var end = new CaretPosition(start.Position, true);
        if (_finder.Find(start) is not { } startPlace || _finder.Find(end) is not { } endPlace || startPlace.IsSameLine(endPlace))
        {
            return start;
        }

        return point.Top < endPlace.LineRect.Bottom
            ? end
            : start;
    }

    private static LayoutUnit GetMiddle(PhysicalRect rect)
    {
        return rect.Top + (rect.Size.Height / 2);
    }

    // The middles of all lines in one direction, starting with the closest one
    private List<LayoutUnit> FindLineMiddles(LayoutUnit start, bool isDown)
    {
        var middles = new SortedSet<LayoutUnit>();
        AddLineMiddles(_root, LayoutUnit.Zero, start, isDown, middles);
        var result = new List<LayoutUnit>(middles);
        if (!isDown)
        {
            result.Reverse();
        }

        return result;
    }

    private static void AddLineMiddles(BoxFragment box, LayoutUnit top, LayoutUnit start, bool isDown, SortedSet<LayoutUnit> middles)
    {
        if (box.Children.IsEmpty && box.Lines.IsEmpty)
        {
            AddMiddle(new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, top), box.Size), start, isDown, middles);
            return;
        }

        foreach (var child in box.Children)
        {
            AddLineMiddles(child.Fragment, top + child.Offset.Top, start, isDown, middles);
        }

        foreach (var item in box.Lines)
        {
            if (item.Kind is LineItemKind.Line)
            {
                AddMiddle(item.Rect.Move(new PhysicalOffset(LayoutUnit.Zero, top)), start, isDown, middles);
            }
            else if (item.Box is { IsInlineBox: false } atomicBox)
            {
                AddLineMiddles(atomicBox, top + item.Rect.Top, start, isDown, middles);
            }
        }
    }

    private static void AddMiddle(PhysicalRect rect, LayoutUnit start, bool isDown, SortedSet<LayoutUnit> middles)
    {
        var middle = GetMiddle(rect);
        var isRightDirection = isDown
            ? middle > start
            : middle < start;
        if (isRightDirection)
        {
            middles.Add(middle);
        }
    }
}
