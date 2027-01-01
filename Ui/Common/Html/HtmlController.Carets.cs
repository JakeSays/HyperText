using System;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Carets;
using HyperText.Editing.Content;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Scrolling;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Html;

// The end of the selection that the keyboard moves. The editor also displays a caret there.
internal abstract partial class HtmlController
{
    // The distance between a place that the user should see and the edge of the visible part
    private const double UsualMargin = 8;

    // The place of the caret if it is not clear from the selection, for example at the end of a
    // wrapped line
    private CaretPosition? _caret;

    // Where the user started to move up or down
    private LayoutUnit? _horizontalPlace;

    // The content as the caret goes through it, or null before the first message
    private protected virtual ContentTree? FindContentTree()
    {
        return _loadedDocument is { Document: { } document } loadedDocument && (Node?)document.Body is HtmlElement body
            ? new ContentTree(loadedDocument.Styles, body)
            : null;
    }

    private protected CaretFinder? CreateFinder()
    {
        return FindContentTree() is { } tree && CurrentPage is { } page
            ? new CaretFinder(tree, page.Text, page.Root, FindCaretWidth())
            : null;
    }

    private protected CaretMover? CreateMover()
    {
        return FindContentTree() is { } tree && CreateFinder() is { } finder
            ? new CaretMover(tree, CurrentPage!.Root, finder)
            : null;
    }

    private protected CaretPosition? FindCaret()
    {
        if (Document?.Selection.Focus is not { } focus)
        {
            return null;
        }

        return _caret is { } caret && caret.Position == focus
            ? caret
            : new CaretPosition(focus);
    }

    // The caret is at a point where the user clicked.
    private protected void RememberCaret(CaretPosition? caret)
    {
        _caret = caret;
        _horizontalPlace = null;
    }

    // Moves the caret, or the end of the selection.
    private protected void MoveCaret(CaretMovement movement, bool extendsSelection)
    {
        if (CreateMover() is not { } mover || FindCaret() is not { } caret || Document is not { Selection: { Anchor: { } anchor } selection })
        {
            return;
        }

        CaretPosition target;
        if (!extendsSelection && !selection.IsCollapsed && movement is CaretMovement.PreviousLetter or CaretMovement.NextLetter)
        {
            // The first key press only goes to one end of the selection.
            var isBackward = selection.Focus!.Value.CompareTo(anchor) < 0;
            target = movement is CaretMovement.PreviousLetter == isBackward
                ? caret
                : new CaretPosition(anchor);
            _horizontalPlace = null;
        }
        else
        {
            var visibleHeight = Host.FindScrollArea(ScrollAxis.Vertical)?.ViewportSize.Height ?? Host.Size.Height;
            var pageHeight = LayoutUnit.FromPixels((float)(visibleHeight * Host.Scaling));
            target = mover.Move(caret, movement, pageHeight, ref _horizontalPlace);
            var outerPosition = UndividedContent.Leave(target.Position, target.Position.CompareTo(caret.Position) > 0);
            if (outerPosition != target.Position)
            {
                target = new CaretPosition(outerPosition);
            }
        }

        var position = target.Position;
        if (extendsSelection)
        {
            selection.SetBaseAndExtent(anchor.Node, anchor.Offset, position.Node, position.Offset);
        }
        else
        {
            selection.Collapse(position.Node, position.Offset);
        }

        _caret = target;
        ReportSelection();
        ShowCaret();
    }

    // Scrolls the container if the caret is outside the visible part.
    private protected virtual void ShowCaret()
    {
        if (FindCaret() is { } caret && CreateFinder()?.Find(caret) is { } place)
        {
            ShowPlace(place.Box.Node, FindBounds(place.PageRect));
        }
    }

    // Scrolls everything around a place in the message until the user can see it. The node is the
    // innermost box around it.
    private protected void ShowPlace(LayoutNode? node, ViewRect bounds, double margin = UsualMargin)
    {
        ShowArea(ShowInBoxes(node, bounds, margin).Inflate(margin));
    }

    private protected void ShowElement(Element element, ViewRect bounds)
    {
        if (CurrentPage?.Text.FindBox(element) is { } node)
        {
            var margins = ScrollPlacements.FindMargins(node.Style);
            var scaling = Host.Scaling;
            bounds = bounds.Inflate(
                margins.Left.ToDouble() / scaling,
                margins.Top.ToDouble() / scaling,
                margins.Right.ToDouble() / scaling,
                margins.Bottom.ToDouble() / scaling);
        }

        ShowPlace(FindSurroundingNode(element), bounds);
    }

    // The place in the control
    private protected ViewRect FindBounds(PhysicalRect rect)
    {
        var scaling = Host.Scaling;
        return new ViewRect(
            rect.Left.ToSingle() / scaling,
            rect.Top.ToSingle() / scaling,
            rect.Size.Width.ToSingle() / scaling,
            rect.Size.Height.ToSingle() / scaling);
    }

    // The movement that a key stands for, or null. The keys are the same as in the text boxes of
    // the operating system.
    private protected CaretMovement? FindMovement(KeyboardShortcuts shortcuts, KeyInput keyInput, out bool extendsSelection)
    {
        extendsSelection = false;
        if (FindLineMovement(shortcuts, keyInput) is { } movement)
        {
            return movement;
        }

        extendsSelection = true;
        if (FindLineMovementWithSelection(shortcuts, keyInput) is { } selectingMovement)
        {
            return selectingMovement;
        }

        extendsSelection = keyInput.Modifiers.HasFlag(shortcuts.SelectionModifiers);
        var modifiers = keyInput.Modifiers & ~shortcuts.SelectionModifiers;
        var isWord = modifiers == shortcuts.WordModifiers;
        if (!isWord && modifiers is not InputModifiers.None)
        {
            return null;
        }

        return keyInput.Key switch
        {
            // The arrow shows the direction on the screen.
            InputKey.Left => FindHorizontalMovement(IsRightToLeft(), isWord),
            InputKey.Right => FindHorizontalMovement(!IsRightToLeft(), isWord),
            InputKey.Up when isWord => CaretMovement.PreviousParagraph,
            InputKey.Up => CaretMovement.LineUp,
            InputKey.Down when isWord => CaretMovement.NextParagraph,
            InputKey.Down => CaretMovement.LineDown,
            InputKey.PageUp => CaretMovement.PageUp,
            InputKey.PageDown => CaretMovement.PageDown,
            _ => null,
        };
    }

    private static CaretMovement? FindLineMovement(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.DocumentStart, keyInput))
        {
            return CaretMovement.DocumentStart;
        }

        if (shortcuts.Matches(ShortcutKind.DocumentEnd, keyInput))
        {
            return CaretMovement.DocumentEnd;
        }

        if (shortcuts.Matches(ShortcutKind.LineStart, keyInput))
        {
            return CaretMovement.LineStart;
        }

        return shortcuts.Matches(ShortcutKind.LineEnd, keyInput)
            ? CaretMovement.LineEnd
            : null;
    }

    private static CaretMovement? FindLineMovementWithSelection(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.DocumentStartWithSelection, keyInput))
        {
            return CaretMovement.DocumentStart;
        }

        if (shortcuts.Matches(ShortcutKind.DocumentEndWithSelection, keyInput))
        {
            return CaretMovement.DocumentEnd;
        }

        if (shortcuts.Matches(ShortcutKind.LineStartWithSelection, keyInput))
        {
            return CaretMovement.LineStart;
        }

        return shortcuts.Matches(ShortcutKind.LineEndWithSelection, keyInput)
            ? CaretMovement.LineEnd
            : null;
    }

    private static CaretMovement FindHorizontalMovement(bool isForward, bool isWord)
    {
        if (isWord)
        {
            return isForward
                ? CaretMovement.NextWord
                : CaretMovement.PreviousWord;
        }

        return isForward
            ? CaretMovement.NextLetter
            : CaretMovement.PreviousLetter;
    }

    // Whether the text beside the caret goes from the right to the left.
    private protected virtual bool IsRightToLeft()
    {
        return FindCaret() is { } caret && CreateFinder()?.Find(caret) is { IsRightToLeft: true };
    }

    // One pixel of the screen, or more if everything is larger
    private protected float FindCaretWidth()
    {
        return MathF.Max(1, MathF.Round((float)Host.Scaling));
    }
}
