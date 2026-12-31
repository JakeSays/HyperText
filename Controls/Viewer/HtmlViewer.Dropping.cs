using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using HyperText.Controls.Fields;
using HyperText.Controls.Html;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Carets;
using HyperText.Editing.Fields;
using HyperText.Layout.Forms;
using HyperText.Layout.Positions;
using HyperText.Painting.Display;
using HyperText.Style.Selectors;
using DataTransfer = Avalonia.Input.DataTransfer;
using InputElement = HyperText.Dom.Elements.InputElement;

namespace HyperText.Controls.Viewer;

// Dropping files and text on form fields, and dragging the selected text of a field to another
// place
public sealed partial class HtmlViewer
{
    private readonly EdgeScroller _dropScroller = new();

    // The place of the mouse in the container that scrolls, while the user drags something over the
    // message
    private Point? _dropPoint;

    // The field that would get the content, and whether it can use it
    private HtmlElement? _dropField;
    private bool _allowsDrop;

    // The caret at the place in a text field where the user would drop something, or null
    private DisplayList? _dropList;

    // The mouse button that the user has pressed on the selection of a field. A movement drags the
    // text, and a release removes the selection.
    private PointerPressedEventArgs? _fieldSelectionPress;

    // The field whose selected text the user drags, or null
    private FieldEditor? _draggedEditor;

    private static void AcceptDrops()
    {
        DragDrop.AllowDropProperty.OverrideDefaultValue<HtmlViewer>(true);
        DragDrop.DragEnterEvent.AddClassHandler<HtmlViewer>(static (viewer, e) => viewer.OnDragOver(e));
        DragDrop.DragOverEvent.AddClassHandler<HtmlViewer>(static (viewer, e) => viewer.OnDragOver(e));
        DragDrop.DragLeaveEvent.AddClassHandler<HtmlViewer>(static (viewer, _) => viewer.EndDrop());
        DragDrop.DropEvent.AddClassHandler<HtmlViewer>(static (viewer, e) => viewer.OnDrop(e));
    }

    // Those of the dropped files that the field can use. A field for a single file does not choose
    // one of several.
    private static ImmutableArray<IStorageItem> FindFiles(InputElement field, IDataTransfer data)
    {
        var items = data.TryGetFiles() ?? [];
        if (field.HasAttribute(HtmlAttribute.Webkitdirectory))
        {
            return [.. items.OfType<IStorageFolder>().Take(1)];
        }

        ImmutableArray<IStorageItem> files = [.. items.OfType<IStorageFile>()];
        return files.Length <= 1 || field.IsMultiple
            ? files
            : [];
    }

    private void OnDragOver(DragEventArgs e)
    {
        var point = e.GetPosition(this);
        var field = FindDropField(point, e.DataTransfer);
        if (InputEnabled && FindScroller(Orientation.Vertical) is { } scroller)
        {
            _dropPoint = e.GetPosition(scroller);
            _dropScroller.Update(scroller, _dropPoint.Value);
        }

        if (field != _dropField)
        {
            LeaveDropField();
            EnterDropField(field, e.DataTransfer);
        }

        if (field is null)
        {
            RefuseDrop(e);
            return;
        }

        e.Handled = true;
        var isPossible = _allowsDrop
            && (field is InputElement { FieldKind: FieldKind.File } || ShowDropPlace((TextFieldElement)field, point));
        e.DragEffects = isPossible
            ? FindDropEffect(e, _draggedEditor is not null)
            : DragDropEffects.None;
    }

    private void OnDrop(DragEventArgs e)
    {
        var point = e.GetPosition(this);
        var field = FindDropField(point, e.DataTransfer);
        EndDrop();
        switch (field)
        {
            case null:
                RefuseDrop(e);
                break;
            case InputElement { FieldKind: FieldKind.File } fileField:
                e.Handled = true;
                DropFiles(fileField, e);
                break;
            default:
                e.Handled = true;
                DropText((TextFieldElement)field, point, e);
                break;
        }
    }

    // Something around the control can still use the content.
    private void RefuseDrop(DragEventArgs e)
    {
        if (this.FindAncestorOfType<Interactive>() is not { } parent || !DragDrop.GetAllowDrop(parent))
        {
            e.Handled = true;
            e.DragEffects = DragDropEffects.None;
        }
    }

    // The field at a point if it can contain this kind of content, or else null
    private HtmlElement? FindDropField(Point point, IDataTransfer data)
    {
        if (FindHit(point) is not { } hit || FindField(hit) is not { IsActuallyDisabled: false } field)
        {
            return null;
        }

        return field switch
        {
            InputElement { FieldKind: FieldKind.File } when data.Contains(DataFormat.File) => field,
            TextFieldElement textField when FieldText.IsTextField(textField) && data.Contains(DataFormat.Text) && FindEditor(textField).IsEditable => field,
            _ => null,
        };
    }

    private void EnterDropField(HtmlElement? field, IDataTransfer data)
    {
        _dropField = field;
        _allowsDrop = field is not null;
        if (field is InputElement { FieldKind: FieldKind.File } fileField)
        {
            _allowsDrop = !FindFiles(fileField, data).IsEmpty;
            if (_allowsDrop)
            {
                // As in Chrome, the button looks as if the user pressed it.
                ChangeActiveTarget(new PointerTarget(fileField, [PartNames.FileButton], false));
            }
        }
    }

    private void LeaveDropField()
    {
        if (_dropField is InputElement { FieldKind: FieldKind.File })
        {
            ChangeActiveTarget(null);
        }

        _dropField = null;
        if (_dropList is not null)
        {
            _dropList = null;
            UpdateTopList();
        }
    }

    private void EndDrop()
    {
        _dropScroller.Stop();
        _dropPoint = null;
        LeaveDropField();
    }

    // The place for a text, or null if the user cannot drop it there. A text cannot move into
    // itself.
    private FieldPosition? FindDropPosition(TextFieldElement field, Point point, out CaretPlace? caret)
    {
        caret = null;
        if (FindUpdatedPage() is not { } page || FindText(page, field) is not { } text)
        {
            return null;
        }

        var position = text.FindPosition(FindPlace(point));
        if (_draggedEditor is { } source && source.Field == field && position.Offset >= source.Start && position.Offset <= source.End)
        {
            return null;
        }

        caret = text.FindCaret(position);
        return position;
    }

    // Draws a caret where the text would go. The selection stays, because the user can still cancel
    // this. The result is false if the text cannot go there.
    private bool ShowDropPlace(TextFieldElement field, Point point)
    {
        _dropList = null;
        if (FindDropPosition(field, point, out var caret) is not null && caret is { } place && CurrentPage is { } page)
        {
            var marks = new PageMarks();
            marks.SetCaret(place.Box.Node, place.Rect);
            _dropList = PaintMarks(page, marks, BlinkingCaret.FindColor(page, place));
        }

        UpdateTopList();
        return caret is not null;
    }

    // The message has moved below the mouse.
    private void UpdateDropPlace()
    {
        if (_dropPoint is not { } place || FindScroller(Orientation.Vertical)?.TranslatePoint(place, this) is not { } point)
        {
            return;
        }

        if (_dropField is TextFieldElement field && FieldText.IsTextField(field) && FindHit(point) is { } hit && FindField(hit) == field)
        {
            ShowDropPlace(field, point);
        }
        else
        {
            LeaveDropField();
        }
    }

    private void DropFiles(InputElement field, DragEventArgs e)
    {
        var files = FindFiles(field, e.DataTransfer);
        e.DragEffects = files.IsEmpty
            ? DragDropEffects.None
            : FindDropEffect(e, false);
        if (e.DragEffects is not DragDropEffects.None)
        {
            _ = ReadFiles(field, files);
        }
    }

    private async Task ReadFiles(InputElement field, ImmutableArray<IStorageItem> items)
    {
        if (LoadedDocument is not { } loadedDocument)
        {
            return;
        }

        var files = items is [IStorageFolder folder]
            ? await FilePicker.ReadFolder(folder, loadedDocument.Lifetime)
            : await FilePicker.ReadFiles([.. items.OfType<IStorageFile>()]);
        if (LoadedDocument == loadedDocument && CanUseField(field) && !files.IsEmpty)
        {
            ApplyFiles(field, files);
        }
    }

    private void DropText(TextFieldElement field, Point point, DragEventArgs e)
    {
        var text = e.DataTransfer.TryGetText();
        e.DragEffects = FindDropEffect(e, _draggedEditor is not null);
        if (string.IsNullOrEmpty(text) || e.DragEffects is DragDropEffects.None || FindDropPosition(field, point, out _) is not { Offset: var offset })
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        Focus(NavigationMethod.Pointer);
        FocusField(field);
        if (e.DragEffects is DragDropEffects.Move && _draggedEditor?.Field == field)
        {
            // The text has its new place already, so the end of the movement does not remove it.
            _draggedEditor = null;
            UseText(editor => editor.MoveSelection(offset));
        }
        else
        {
            UseText(editor => editor.Drop(text, offset));
        }

        UpdateSuggestions();
    }

    // Whether the user has pressed the selected text of a field. The result is always false for a
    // password.
    private bool StartFieldDrag(FieldEditor editor, PointerPressedEventArgs e)
    {
        if (e is not { ClickCount: 1, KeyModifiers: KeyModifiers.None } || editor.SelectedText.Length == 0 || CurrentPage is not { } page)
        {
            return false;
        }

        var marks = new PageMarks();
        AddMarks(page, marks);
        if (!IsMarked(e.GetPosition(this), page, marks))
        {
            return false;
        }

        _fieldSelectionPress = e;
        return true;
    }

    // The result is true if the user has pressed the selected text.
    private bool ContinueFieldDrag(PointerEventArgs e)
    {
        if (_fieldSelectionPress is not { } press)
        {
            return false;
        }

        if (IsMovement(press, e))
        {
            EndFieldPress();
            _ = DragText(press);
        }

        return true;
    }

    // The user has clicked the selected text, but did not move it.
    private void CompleteFieldClick()
    {
        if (_fieldSelectionPress is { } press && _fieldEditor is { } editor && FindFieldText() is { } text)
        {
            var position = text.FindPosition(FindPlace(press.GetPosition(this)));
            editor.Select(position.Offset, position);
            ShowTextChange(false);
        }

        _fieldSelectionPress = null;
    }

    private async Task DragText(PointerPressedEventArgs press)
    {
        if (_fieldEditor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return;
        }

        var text = editor.SelectedText;
        var item = new DataTransferItem();
        item.SetText(text);
        var data = new DataTransfer();
        data.Add(item);
        _draggedEditor = editor;
        try
        {
            var effects = editor.IsEditable
                ? DragDropEffects.Copy | DragDropEffects.Move
                : DragDropEffects.Copy;
            var effect = await DragDrop.DoDragDropAsync(press, data, effects);
            if (effect is DragDropEffects.Move && LoadedDocument == loadedDocument && _draggedEditor is not null && editor.SelectedText == text)
            {
                RemoveDraggedText(editor);
            }
        }
        finally
        {
            _draggedEditor = null;
        }
    }

    // Another field or program has the text now.
    private void RemoveDraggedText(FieldEditor editor)
    {
        if (editor == _fieldEditor)
        {
            UseText(static editor => editor.Delete(CaretMovement.PreviousLetter, null));
            return;
        }

        UseField(() =>
        {
            editor.Delete(CaretMovement.PreviousLetter, null);
            editor.Complete();
        });
    }
}
