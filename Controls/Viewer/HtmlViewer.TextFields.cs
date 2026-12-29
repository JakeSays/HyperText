using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Input.TextInput;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Std.Html.Controls.Fields;
using Std.Html.Controls.Messages;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Forms;
using Std.Html.Editing.Carets;
using Std.Html.Editing.Fields;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Positions;
using Std.Html.Painting.Pages;
using Std.Html.Style;
using InputElement = Std.Html.Dom.Elements.InputElement;

namespace Std.Html.Controls.Viewer;

// Typing into text fields
public sealed partial class HtmlViewer
{
    private static readonly TimeSpan DragInterval = TimeSpan.FromMilliseconds(30);

    private readonly BlinkingCaret _fieldCaret;
    private readonly MessageInputClient _inputClient;
    private readonly DispatcherTimer _fieldDragTimer = new() { Interval = DragInterval };

    // The fields that the user has worked with. Their changes stay reversible after the user has left them.
    private readonly Dictionary<TextFieldElement, FieldEditor> _fieldEditors = [];

    // The text field that has the focus, or null
    private FieldEditor? _fieldEditor;

    // The selection while the user drags the mouse, and the last place of the mouse in the window
    private FieldDrag? _fieldDrag;
    private Point _fieldDragPoint;

    internal override Rect LastCaretBounds => FindBounds(_fieldCaret.PageRect);

    private protected override string? SelectedFieldText => _fieldEditor is { HasSelection: true } editor
        ? editor.SelectedText
        : null;

    static HtmlViewer()
    {
        AcceptDrops();
        TextInputMethodClientRequestedEvent.AddClassHandler<HtmlViewer>(static (viewer, e) =>
        {
            if (viewer._fieldEditor is { IsEditable: true })
            {
                e.Client = viewer._inputClient;
            }
        });
    }

    /// <summary>Creates an empty control.</summary>
    public HtmlViewer()
    {
        _fieldCaret = new BlinkingCaret(UpdateTopList);
        _inputClient = new MessageInputClient(this);
        _fieldDragTimer.Tick += (_, _) => ContinueTextDragOutside();
        _stepTimer.Tick += (_, _) => RepeatStep();
        _dropScroller.Scrolled += UpdateDropPlace;
    }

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

    /// <summary>Adds the text that the user types to the current field.</summary>
    /// <param name="e">The text.</param>
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (e.Handled || RemoveControlCharacters(e.Text) is not { Length: > 0 } text)
        {
            return;
        }

        if (_fieldEditor is not null)
        {
            UseText(editor => editor.Insert(text, true));
            UpdateSuggestions();
            e.Handled = true;
        }
        else if (_dateEditor is not null)
        {
            UseDate(editor => editor.Type(text));
            e.Handled = true;
        }
        else if (CurrentField is SelectElement select)
        {
            SearchOption(select, text);
            e.Handled = true;
        }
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

    // Tells the input method which kind of text comes next. Phones display different keyboards for them.
    private void AdaptInputMethod(TextFieldElement? field)
    {
        var kind = (field as InputElement)?.FieldKind;
        var contentType = kind switch
        {
            FieldKind.Search => TextInputContentType.Search,
            FieldKind.Telephone => TextInputContentType.Digits,
            FieldKind.WebAddress => TextInputContentType.Url,
            FieldKind.MailAddress => TextInputContentType.Email,
            FieldKind.Password => TextInputContentType.Password,
            FieldKind.Number => TextInputContentType.Number,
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
            FieldKind.Button => TextInputContentType.Normal,
            _ => throw new ArgumentException("The kind of the field is not defined.", nameof(field)),
        };
        TextInputOptions.SetContentType(this, contentType);
        TextInputOptions.SetIsSensitive(this, kind is FieldKind.Password);
        TextInputOptions.SetMultiline(this, field is TextAreaElement);
        _inputClient.Reset();
        RaiseEvent(new TextInputMethodClientRequeryRequestedEventArgs { RoutedEvent = InputMethod.TextInputMethodClientRequeryRequestedEvent });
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
        CloseList();
        CloseColors();
        CloseDates();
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

    // The place of the caret depends on the layout, so this happens at once. A click does not scroll the text, because the user already sees the place.
    private void ShowTextChange(bool scrollsToCaret = true)
    {
        ReportSelection();
        UpdatePage();
        UpdateLayout();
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
        _inputClient.ReportCaret();
    }

    // The caret would be misleading in a field that the user cannot change.
    private void UpdateTopList()
    {
        var caret = _fieldEditor is { IsEditable: true, HasSelection: false } && IsKeyboardFocusWithin
            ? _fieldCaret.VisibleList
            : null;
        TopList = _dropList ?? caret;
    }

    private void PressText(PointerPressedEventArgs e)
    {
        if (_fieldEditor is not { } editor || StartFieldDrag(editor, e) || FindFieldText() is not { } text)
        {
            return;
        }

        var position = text.FindPosition(FindPlace(e.GetPosition(this)));
        _fieldDrag = e.KeyModifiers.HasFlag(KeyModifiers.Shift)
            ? new FieldDrag(editor, new FieldPosition(editor.Anchor), 1)
            : new FieldDrag(editor, position, e.ClickCount);
        _fieldDrag.Select(position);
        if (e is { ClickCount: 2, KeyModifiers: KeyModifiers.None } && SelectSpacesAfterWords)
        {
            editor.IncludeSpaces();
        }

        ShowTextChange(false);
    }

    private void ContinueTextDrag(PointerEventArgs e)
    {
        if (_fieldDrag is not null)
        {
            _fieldDragPoint = e.GetPosition(TopLevel.GetTopLevel(this));
            var point = e.GetPosition(this);
            ExtendTextDrag(point, IsOutsideOfField(point));
            _fieldDragTimer.Start();
        }
    }

    // While the mouse is outside of the field, the text moves on and on.
    private void ContinueTextDragOutside()
    {
        if (TopLevel.GetTopLevel(this)?.TranslatePoint(_fieldDragPoint, this) is { } point && IsOutsideOfField(point))
        {
            ExtendTextDrag(point, true);
        }
    }

    private bool IsOutsideOfField(Point point)
    {
        return _fieldEditor is { } editor
            && FindStopBounds(new StyleTarget(editor.Field)) is { } bounds
            && !bounds.Contains(point);
    }

    private void ExtendTextDrag(Point point, bool scrollsToCaret)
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

    // The result tells whether the text field uses the key. All other keys produce text, or move the focus.
    private bool ProcessTextKey(FieldEditor editor, KeyEventArgs e)
    {
        // The input method uses all keys while the user composes a text.
        return editor.CompositionStart is null
            && this.GetPlatformSettings()?.HotkeyConfiguration is { } shortcuts
            && (ProcessClipboardKey(editor, shortcuts, e)
                || ProcessHistoryKey(shortcuts, e)
                || ProcessDeletionKey(shortcuts, e)
                || ProcessLineKey(editor, e)
                || ProcessMovementKey(editor, shortcuts, e));
    }

    private bool ProcessClipboardKey(FieldEditor editor, PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.Copy, e))
        {
            _ = Copy();
            return true;
        }

        if (Matches(shortcuts.Cut, e))
        {
            _ = CutText(editor);
            return true;
        }

        if (Matches(shortcuts.Paste, e))
        {
            _ = PasteText(editor);
            return true;
        }

        if (!Matches(shortcuts.SelectAll, e))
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
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard
            && await clipboard.TryGetTextAsync() is { Length: > 0 } text
            && _fieldEditor == editor)
        {
            UseText(editor => editor.Insert(text, false));
            UpdateSuggestions();
        }
    }

    private bool ProcessHistoryKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (Matches(shortcuts.Undo, e))
        {
            UseText(static editor => editor.Undo());
            return true;
        }

        if (Matches(shortcuts.Redo, e))
        {
            UseText(static editor => editor.Redo());
            return true;
        }

        return false;
    }

    private bool ProcessDeletionKey(PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (e.Key is not (Key.Back or Key.Delete))
        {
            return false;
        }

        var isForward = e.Key is Key.Delete;
        CaretMovement movement;
        if (DeletesLine(shortcuts, e.KeyModifiers))
        {
            movement = isForward
                ? CaretMovement.LineEnd
                : CaretMovement.LineStart;
        }
        else if (e.KeyModifiers == shortcuts.WholeWordTextActionModifiers)
        {
            movement = isForward
                ? CaretMovement.NextWord
                : CaretMovement.PreviousWord;
        }
        else if (e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift)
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
    private bool ProcessLineKey(FieldEditor editor, KeyEventArgs e)
    {
        var isPlain = e.KeyModifiers is KeyModifiers.None;
        switch (e.Key)
        {
            case Key.Enter when editor.HasSeveralLines && e.KeyModifiers is KeyModifiers.None or KeyModifiers.Shift:
                UseText(static editor => editor.Insert("\n", true));
                return true;
            case Key.Enter when isPlain:
                SubmitByEnter(editor.Field);
                return true;
            case Key.Escape when isPlain && editor is { Field: InputElement { FieldKind: FieldKind.Search }, Text.Length: > 0 }:
                UseText(static editor => editor.ReplaceText(""));
                return true;
            case Key.Up or Key.Down when isPlain && editor.Field is InputElement { FieldKind: FieldKind.Number }:
                var step = e.Key is Key.Up
                    ? 1
                    : -1;
                UseText(editor => editor.Step(step));
                return true;
            case Key.Down when isPlain && editor.Field is InputElement { DataList: not null } input:
                OpenSuggestions(input);
                return true;
            default:
                return false;
        }
    }

    private bool ProcessMovementKey(FieldEditor editor, PlatformHotkeyConfiguration shortcuts, KeyEventArgs e)
    {
        if (FindMovement(shortcuts, e, out var extendsSelection) is not { } movement)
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
        editor.Move(movement, extendsSelection, FindFieldText(), LayoutUnit.FromPixels(visibleHeight * GetScaling()));
        ShowTextChange();
        return true;
    }
}
