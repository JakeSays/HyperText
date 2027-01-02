using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Carets;
using HyperText.Editing.Fields;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Viewer;

// Typing into text fields
internal sealed partial class ViewerController
{
    private static readonly TimeSpan DragInterval = TimeSpan.FromMilliseconds(30);

    private readonly BlinkingCaret _fieldCaret;
    private readonly ControllerTimer _fieldDragTimer;

    // The fields that the user has worked with. Their changes stay reversible after the user has
    // left them.
    private readonly Dictionary<TextFieldElement, FieldEditor> _fieldEditors = [];

    // The text field that has the focus, or null
    private FieldEditor? _fieldEditor;

    // The selection while the user drags the mouse, and the last place of the mouse in the window
    private FieldDrag? _fieldDrag;
    private ViewPoint _fieldDragPoint;

    internal override bool AcceptsText => _fieldEditor is { IsEditable: true };

    internal override ViewRect LastCaretBounds => FindBounds(_fieldCaret.PageRect);

    private protected override string? SelectedFieldText => _fieldEditor is { HasSelection: true } editor
        ? editor.SelectedText
        : null;

    internal override string FindSurroundingText(out int start, out int end)
    {
        start = 0;
        end = 0;
        if (_fieldEditor is not { IsPassword: false } editor)
        {
            return "";
        }

        start = editor.Start;
        end = editor.End;
        return editor.Text;
    }

    internal override void SetComposition(string text)
    {
        UseText(editor =>
        {
            editor.Compose(text);
            return true;
        });
    }

    // Adds the text that the user types to the current field.
    internal override bool EnterText(string? typedText)
    {
        ShowChanges();
        if (RemoveControlCharacters(typedText) is not { Length: > 0 } text)
        {
            return false;
        }

        if (_fieldEditor is not null)
        {
            UseText(editor => editor.Insert(text, true));
            UpdateSuggestions();
            return true;
        }

        if (_dateEditor is not null)
        {
            UseDate(editor => editor.Type(text));
            return true;
        }

        if (CurrentField is SelectElement select)
        {
            SearchOption(select, text);
            return true;
        }

        return false;
    }

    private protected override void OnPageChanged()
    {
        UpdateFieldCaret();
    }

    private protected override void AddMarks(RenderedPage page, PageMarks marks)
    {
        if (_fieldEditor is not { } editor || FindText(page, editor.Field) is not { } text)
        {
            return;
        }

        if (editor.HasSelection)
        {
            marks.Add(text.Block, text.FindCharacters(editor.Start, editor.End), MarkKind.Selection);
        }

        if (editor.CompositionStart is { } start && start < editor.Focus.Offset)
        {
            marks.Add(text.Block, text.FindCharacters(start, editor.Focus.Offset), MarkKind.Composition);
        }
    }

    private protected override bool IsRightToLeft()
    {
        return _fieldEditor is { } editor
            ? FindFieldText()?.FindCaret(editor.Focus).IsRightToLeft is true
            : base.IsRightToLeft();
    }

    private FieldText? FindFieldText()
    {
        return _fieldEditor is { } editor && FindUpdatedPage() is { } page
            ? FindText(page, editor.Field)
            : null;
    }

    private FieldText? FindText(RenderedPage page, TextFieldElement field)
    {
        return FieldText.Find(page.Root, page.Text.FindBox(field), FindCaretWidth());
    }

    // Starts to edit the text field that has the focus now, and completes the previous one.
    private void FollowFocus()
    {
        FollowDateFocus();
        var field = CurrentField is TextFieldElement element && FieldText.IsTextField(element)
            ? element
            : null;
        if (field == _fieldEditor?.Field)
        {
            _fieldEditor?.Update();
            return;
        }

        var previousEditor = _fieldEditor;
        _fieldEditor = field is null
            ? null
            : FindEditor(field);
        previousEditor?.Complete();
        AdaptInputMethod(field);
        ReportSelection();
        if (field is null)
        {
            _fieldCaret.Stop();
        }
        else
        {
            _fieldCaret.Restart();
        }
    }

    private FieldEditor FindEditor(TextFieldElement field)
    {
        if (!_fieldEditors.TryGetValue(field, out var editor))
        {
            editor = new FieldEditor(field, Limits.MaximumHistorySize);
            _fieldEditors.Add(field, editor);
        }

        editor.Update();
        return editor;
    }

    // Passes the kind of text to the input method. Phones display different keyboards for each
    // kind.
    private void AdaptInputMethod(TextFieldElement? field)
    {
        var kind = (field as InputElement)?.FieldKind;
        var inputKind = kind switch
        {
            FieldKind.Search => TextInputKind.Search,
            FieldKind.Telephone => TextInputKind.Digits,
            FieldKind.Uri => TextInputKind.Uri,
            FieldKind.MailAddress => TextInputKind.MailAddress,
            FieldKind.Password => TextInputKind.Password,
            FieldKind.Number => TextInputKind.Number,
            null or
            FieldKind.Hidden or
            FieldKind.Text or
            FieldKind.Date or
            FieldKind.Month or
            FieldKind.Week or
            FieldKind.Time or
            FieldKind.LocalDateTime or
            FieldKind.Range or
            FieldKind.Color or
            FieldKind.CheckBox or
            FieldKind.RadioButton or
            FieldKind.File or
            FieldKind.Submit or
            FieldKind.Image or
            FieldKind.Reset or
            FieldKind.Button => TextInputKind.Normal,
            _ => throw new ArgumentException("The kind of the field is not defined.", nameof(field)),
        };
        Host.AdaptInputMethod(inputKind, kind is FieldKind.Password, field is TextAreaElement);
    }

    private void ForgetFields()
    {
        _fieldEditors.Clear();
        _fieldEditor = null;
        _pressedField = null;
        _resizedElement = null;
        _spaceField = null;
        _problem = null;
        _problemMessage.Close();
        _optionSelector = null;
        _dateEditor = null;
        _draggedEditor = null;
        EndDrop();
        ClosePopups();
        _fieldCaret.Stop();
        EndTextDrag();
    }

    // Runs something that can change the text or the selection.
    private bool UseText(Func<FieldEditor, bool> action)
    {
        if (_fieldEditor is not { } editor)
        {
            return false;
        }

        var isDone = false;
        UseField(() => isDone = action(editor));
        if (_fieldEditor == editor)
        {
            ShowTextChange();
        }

        return isDone;
    }

    // The place of the caret depends on the layout, so this happens at once. A click does not
    // scroll the text, because the user already sees the place.
    private void ShowTextChange(bool scrollsToCaret = true)
    {
        UpdatePage();
        Host.UpdateLayout();
        ReportSelection();
        UpdateFieldCaret();
        if (scrollsToCaret && _fieldCaret.List is not null)
        {
            ShowPlace(_fieldCaret.Node, LastCaretBounds, 0);
        }

        _fieldCaret.Restart();
    }

    private void UpdateFieldCaret()
    {
        var place = _fieldEditor is { } editor && CurrentPage is { } page
            ? FindText(page, editor.Field)?.FindCaret(editor.Focus)
            : null;
        _fieldCaret.Move(CurrentPage, place, _fieldEditor is { CompositionStart: not null });
        Host.ReportCaret();
    }

    // The caret would be misleading in a field that the user cannot change.
    private void UpdateTopList()
    {
        var caret = _fieldEditor is { IsEditable: true, HasSelection: false } && Host.HasFocusInside
            ? _fieldCaret.VisibleList
            : null;
        TopList = _dropList ?? caret;
    }

    private void PressText(PointerInput pointer)
    {
        if (_fieldEditor is not { } editor || StartFieldDrag(editor, pointer) || FindFieldText() is not { } text)
        {
            return;
        }

        var position = text.FindPosition(FindPlace(pointer.Position));
        _fieldDrag = pointer.Modifiers.HasFlag(InputModifiers.Shift)
            ? new FieldDrag(editor, new FieldPosition(editor.Anchor), 1)
            : new FieldDrag(editor, position, pointer.ClickCount);
        _fieldDrag.Select(position);
        if (pointer is { ClickCount: 2, Modifiers: InputModifiers.None } && SelectSpacesAfterWords)
        {
            editor.IncludeSpaces();
        }

        ShowTextChange(false);
    }

    private void ContinueTextDrag(PointerInput pointer)
    {
        if (_fieldDrag is not null)
        {
            _fieldDragPoint = pointer.WindowPosition;
            var point = pointer.Position;
            ExtendTextDrag(point, IsOutsideOfField(point));
            _fieldDragTimer.Start();
        }
    }

    // While the mouse is outside the field, the text moves on and on.
    private void ContinueTextDragOutside()
    {
        if (Host.ConvertFromWindow(_fieldDragPoint) is { } point && IsOutsideOfField(point))
        {
            ExtendTextDrag(point, true);
        }
    }

    private bool IsOutsideOfField(ViewPoint point)
    {
        return _fieldEditor is { } editor
            && FindStopBounds(new StyleTarget(editor.Field)) is { } bounds
            && !bounds.Contains(point);
    }

    private void ExtendTextDrag(ViewPoint point, bool scrollsToCaret)
    {
        if (_fieldDrag is { } drag && FindFieldText() is { } text)
        {
            drag.Select(text.FindPosition(FindPlace(point)));
            ShowTextChange(scrollsToCaret);
        }
    }

    private void EndTextDrag()
    {
        _fieldDrag = null;
        _fieldSelectionPress = null;
        _fieldDragTimer.Stop();
    }

    // The result is true if the text field uses the key. All other keys produce text, or move the
    // focus.
    private bool ProcessTextKey(FieldEditor editor, KeyInput keyInput)
    {
        // The input method uses all keys while the user composes a text.
        return editor.CompositionStart is null
            && Host.Shortcuts is { } shortcuts
            && (ProcessClipboardKey(editor, shortcuts, keyInput)
                || ProcessHistoryKey(shortcuts, keyInput)
                || ProcessDeletionKey(shortcuts, keyInput)
                || ProcessLineKey(editor, keyInput)
                || ProcessMovementKey(editor, shortcuts, keyInput));
    }

    private bool ProcessClipboardKey(FieldEditor editor, KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.Copy, keyInput))
        {
            _ = Copy();
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.Cut, keyInput))
        {
            _ = CutText(editor);
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.Paste, keyInput))
        {
            _ = PasteText(editor);
            return true;
        }

        if (!shortcuts.Matches(ShortcutKind.SelectAll, keyInput))
        {
            return false;
        }

        SelectText(editor);
        return true;
    }

    private void SelectText(FieldEditor editor)
    {
        editor.SelectAll();
        ShowTextChange();
    }

    private async Task CutText(FieldEditor editor)
    {
        if (editor is { IsEditable: true, SelectedText.Length: > 0 })
        {
            var copying = Copy();
            UseText(static editor => editor.Delete(CaretMovement.PreviousLetter, null));
            await copying;
        }
    }

    private async Task PasteText(FieldEditor editor)
    {
        if (await Host.ReadClipboard() is { } clipboard
            && await clipboard.ReadText() is { Length: > 0 } text
            && _fieldEditor == editor)
        {
            UseText(editor => editor.Insert(text, false));
            UpdateSuggestions();
        }
    }

    private bool ProcessHistoryKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (shortcuts.Matches(ShortcutKind.Undo, keyInput))
        {
            UseText(static editor => editor.Undo());
            return true;
        }

        if (shortcuts.Matches(ShortcutKind.Redo, keyInput))
        {
            UseText(static editor => editor.Redo());
            return true;
        }

        return false;
    }

    private bool ProcessDeletionKey(KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (keyInput.Key is not (InputKey.Back or InputKey.Delete))
        {
            return false;
        }

        var isForward = keyInput.Key is InputKey.Delete;
        CaretMovement movement;
        if (DeletesLine(shortcuts, keyInput.Modifiers))
        {
            movement = isForward
                ? CaretMovement.LineEnd
                : CaretMovement.LineStart;
        }
        else if (keyInput.Modifiers == shortcuts.WordModifiers)
        {
            movement = isForward
                ? CaretMovement.NextWord
                : CaretMovement.PreviousWord;
        }
        else if (keyInput.Modifiers is InputModifiers.None or InputModifiers.Shift)
        {
            movement = isForward
                ? CaretMovement.NextLetter
                : CaretMovement.PreviousLetter;
        }
        else
        {
            return false;
        }

        var text = FindFieldText();
        UseText(editor => editor.Delete(movement, text));
        UpdateSuggestions();
        return true;
    }

    // The keys that have a meaning of their own in some fields
    private bool ProcessLineKey(FieldEditor editor, KeyInput keyInput)
    {
        var isPlain = keyInput.Modifiers is InputModifiers.None;
        switch (keyInput.Key)
        {
            case InputKey.Enter when editor.HasSeveralLines && keyInput.Modifiers is InputModifiers.None or InputModifiers.Shift:
                UseText(static editor => editor.Insert("\n", true));
                return true;
            case InputKey.Enter when isPlain:
                SubmitByEnter(editor.Field);
                return true;
            case InputKey.Escape when isPlain && editor is { Field: InputElement { FieldKind: FieldKind.Search }, Text.Length: > 0 }:
                UseText(static editor => editor.ReplaceText(""));
                return true;
            case InputKey.Up or InputKey.Down when isPlain && editor.Field is InputElement { FieldKind: FieldKind.Number }:
                var step = keyInput.Key is InputKey.Up
                    ? 1
                    : -1;
                UseText(editor => editor.Step(step));
                return true;
            case InputKey.Down when isPlain && editor.Field is InputElement { DataList: not null } input:
                OpenSuggestions(input);
                return true;
            default:
                return false;
        }
    }

    private bool ProcessMovementKey(FieldEditor editor, KeyboardShortcuts shortcuts, KeyInput keyInput)
    {
        if (FindMovement(shortcuts, keyInput, out var extendsSelection) is not { } movement)
        {
            return false;
        }

        if (!editor.HasSeveralLines)
        {
            switch (movement)
            {
                case CaretMovement.LineUp:
                case CaretMovement.LineDown:
                    // As in Chrome, these keys do nothing, and they also do not scroll the message.
                    return true;
                case CaretMovement.PageUp:
                case CaretMovement.PageDown:
                    return false;
            }
        }

        var visibleHeight = FindStopBounds(new StyleTarget(editor.Field))?.Height ?? 0;
        editor.Move(movement, extendsSelection, FindFieldText(), LayoutUnit.FromPixels(visibleHeight * Host.Scaling));
        ShowTextChange();
        return true;
    }
}
