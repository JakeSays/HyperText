using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Carets;
using Std.Html.Editing.Content;
using Std.Html.Layout.Geometry;

namespace Std.Html.Controls.Messages;

// The end of the selection that the keyboard moves. The editor also displays a caret there.
public abstract partial class MessageControl
{
    // The place of the caret if it is not clear from the selection, for example at the end of a wrapped line
    private CaretPosition? _caret;

    // Where the user started to move up or down
    private LayoutUnit? _horizontalPlace;

    // The content as the caret goes through it, or null before the first message
    private protected virtual ContentTree? FindContentTree()
    {
        return _message is { Document: { } document } message && (Node?)document.Body is HtmlElement body
            ? new ContentTree(message.Styles, body)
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
            var visibleHeight = this.FindAncestorOfType<ScrollViewer>()?.Viewport.Height ?? Bounds.Height;
            var pageHeight = LayoutUnit.FromPixels((float)(visibleHeight * GetScaling()));
            target = mover.Move(caret, movement, pageHeight, ref _horizontalPlace);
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

    // Scrolls the container if the caret is outside of the visible part.
    private protected virtual void ShowCaret()
    {
        if (FindCaret() is { } caret && CreateFinder()?.Find(caret) is { } place)
        {
            BringCaretIntoView(FindBounds(place.PageRect));
        }
    }

    private protected void BringCaretIntoView(Rect bounds)
    {
        const double Margin = 8;
        this.BringIntoView(bounds.Inflate(Margin).Intersect(new Rect(Bounds.Size)));
    }

    // The place in the control
    private protected Rect FindBounds(PhysicalRect rect)
    {
        var scaling = GetScaling();
        return new Rect(
            rect.Left.ToSingle() / scaling,
            rect.Top.ToSingle() / scaling,
            rect.Size.Width.ToSingle() / scaling,
            rect.Size.Height.ToSingle() / scaling);
    }

    // The movement that a key stands for, or null. The keys are the same as in a text box of Avalonia.
    private protected CaretMovement? FindMovement(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e, out bool extendsSelection)
    {
        extendsSelection = false;
        if (FindLineMovement(shortcuts, e) is { } movement)
        {
            return movement;
        }

        extendsSelection = true;
        if (FindLineMovementWithSelection(shortcuts, e) is { } selectingMovement)
        {
            return selectingMovement;
        }

        extendsSelection = e.KeyModifiers.HasFlag(shortcuts.SelectionModifiers);
        var modifiers = e.KeyModifiers & ~shortcuts.SelectionModifiers;
        var isWord = modifiers == shortcuts.WholeWordTextActionModifiers;
        if (!isWord && modifiers is not KeyModifiers.None)
        {
            return null;
        }

        return e.Key switch
        {
            // The arrow shows the direction on the screen.
            Key.Left => FindHorizontalMovement(IsRightToLeft(), isWord),
            Key.Right => FindHorizontalMovement(!IsRightToLeft(), isWord),
            Key.Up when isWord => CaretMovement.PreviousParagraph,
            Key.Up => CaretMovement.LineUp,
            Key.Down when isWord => CaretMovement.NextParagraph,
            Key.Down => CaretMovement.LineDown,
            Key.PageUp => CaretMovement.PageUp,
            Key.PageDown => CaretMovement.PageDown,
            _ => null,
        };
    }

    private static CaretMovement? FindLineMovement(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.MoveCursorToTheStartOfDocument, e))
        {
            return CaretMovement.MessageStart;
        }

        if (Matches(shortcuts.MoveCursorToTheEndOfDocument, e))
        {
            return CaretMovement.MessageEnd;
        }

        if (Matches(shortcuts.MoveCursorToTheStartOfLine, e))
        {
            return CaretMovement.LineStart;
        }

        return Matches(shortcuts.MoveCursorToTheEndOfLine, e)
            ? CaretMovement.LineEnd
            : null;
    }

    private static CaretMovement? FindLineMovementWithSelection(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.MoveCursorToTheStartOfDocumentWithSelection, e))
        {
            return CaretMovement.MessageStart;
        }

        if (Matches(shortcuts.MoveCursorToTheEndOfDocumentWithSelection, e))
        {
            return CaretMovement.MessageEnd;
        }

        if (Matches(shortcuts.MoveCursorToTheStartOfLineWithSelection, e))
        {
            return CaretMovement.LineStart;
        }

        return Matches(shortcuts.MoveCursorToTheEndOfLineWithSelection, e)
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
    private bool IsRightToLeft()
    {
        return FindCaret() is { } caret && CreateFinder()?.Find(caret) is { IsRightToLeft: true };
    }

    // One pixel of the screen, or more if everything is larger
    private float FindCaretWidth()
    {
        return MathF.Max(1, MathF.Round((float)GetScaling()));
    }
}
