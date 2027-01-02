using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Forms;
using HyperText.Editing.Carets;
using HyperText.Editing.Fields;
using HyperText.Layout.Forms;
using HyperText.Layout.Positions;
using HyperText.Painting.Display;
using HyperText.Style.Selectors;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Viewer;

// Dropping files and text on form fields, and dragging the selected text of a field to another
// place
internal sealed partial class ViewerController
{
    private readonly EdgeScroller _dropScroller;

    // The place of the mouse in the container that scrolls, while the user drags something over the
    // message
    private ViewPoint? _dropPoint;

    // The field that would get the content, and whether it can use it
    private HtmlElement? _dropField;
    private bool _allowsDrop;

    // The caret at the place in a text field where the user would drop something, or null
    private DisplayList? _dropList;

    // The mouse button that the user has pressed on the selection of a field. A movement drags the
    // text, and a release removes the selection.
    private PointerInput? _fieldSelectionPress;

    // The field whose selected text the user drags, or null
    private FieldEditor? _draggedEditor;

    internal override TransferEffects? DragOver(DropInput drop)
    {
        var field = FindDropField(drop.Position, drop.Source);
        if (InputEnabled
            && Host.FindScrollArea(ScrollAxis.Vertical) is { } scroller
            && scroller.ConvertFromControl(drop.Position) is { } place)
        {
            _dropPoint = place;
            _dropScroller.Update(scroller, place);
        }

        if (field != _dropField)
        {
            LeaveDropField();
            EnterDropField(field, drop.Source);
        }

        if (field is null)
        {
            return null;
        }

        var isPossible = _allowsDrop
            && (field is InputElement { FieldKind: FieldKind.File } || ShowDropPlace((TextFieldElement)field, drop.Position));
        return isPossible
            ? FindDropEffect(drop, _draggedEditor is not null)
            : TransferEffects.None;
    }

    internal override TransferEffects? Drop(DropInput drop)
    {
        var field = FindDropField(drop.Position, drop.Source);
        EndDrop();
        switch (field)
        {
            case null:
                return null;
            case InputElement { FieldKind: FieldKind.File } fileField:
                return DropFiles(fileField, drop);
            default:
                return DropText((TextFieldElement)field, drop);
        }
    }

    internal override void EndDrop()
    {
        _dropScroller.Stop();
        _dropPoint = null;
        LeaveDropField();
    }

    // Those of the dropped files that the field can use. A field for a single file does not choose
    // one of several.
    private static ImmutableArray<TransferFile> FindUsableFiles(InputElement field, ImmutableArray<TransferFile> files)
    {
        if (field.HasAttribute(HtmlAttribute.Webkitdirectory))
        {
            return [.. files.Where(static file => file.IsFolder).Take(1)];
        }

        ImmutableArray<TransferFile> usableFiles = [.. files.Where(static file => !file.IsFolder)];
        return usableFiles.Length <= 1 || field.IsMultiple
            ? usableFiles
            : [];
    }

    // The field at a point if it can contain this kind of content, or else null
    private HtmlElement? FindDropField(ViewPoint point, TransferSource source)
    {
        if (FindHit(point) is not { } hit || FindField(hit) is not { IsActuallyDisabled: false } field)
        {
            return null;
        }

        return field switch
        {
            InputElement { FieldKind: FieldKind.File } when source.Contains(TransferFormat.Files) => field,
            TextFieldElement textField when FieldText.IsTextField(textField) && source.Contains(TransferFormat.Text) && FindEditor(textField).IsEditable => field,
            _ => null,
        };
    }

    private void EnterDropField(HtmlElement? field, TransferSource source)
    {
        _dropField = field;
        _allowsDrop = field is not null;
        if (field is InputElement { FieldKind: FieldKind.File } fileField)
        {
            _allowsDrop = !FindUsableFiles(fileField, source.Files).IsEmpty;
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

    // The place for a text, or null if the user cannot drop it there. A text cannot move into
    // itself.
    private FieldPosition? FindDropPosition(TextFieldElement field, ViewPoint point, out CaretPlace? caret)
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
    private bool ShowDropPlace(TextFieldElement field, ViewPoint point)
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
        if (_dropPoint is not { } place || Host.FindScrollArea(ScrollAxis.Vertical)?.ConvertToControl(place) is not { } point)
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

    private TransferEffects DropFiles(InputElement field, DropInput drop)
    {
        var files = FindUsableFiles(field, drop.Source.Files);
        var effect = files.IsEmpty
            ? TransferEffects.None
            : FindDropEffect(drop, false);
        if (effect is not TransferEffects.None)
        {
            _ = ReadFiles(field, files);
        }

        return effect;
    }

    private async Task ReadFiles(InputElement field, ImmutableArray<TransferFile> files)
    {
        if (LoadedDocument is not { } loadedDocument)
        {
            return;
        }

        var hostFiles = ImmutableArray.CreateBuilder<HostFile>();
        foreach (var file in files)
        {
            hostFiles.AddRange(await file.CreateHostFiles(loadedDocument.Lifetime));
        }

        if (LoadedDocument == loadedDocument && CanUseField(field) && hostFiles.Count > 0)
        {
            ApplyFiles(field, hostFiles.DrainToImmutable());
        }
    }

    private TransferEffects DropText(TextFieldElement field, DropInput drop)
    {
        var effect = FindDropEffect(drop, _draggedEditor is not null);
        if (effect is TransferEffects.None || FindDropPosition(field, drop.Position, out _) is not { Offset: var offset })
        {
            return TransferEffects.None;
        }

        _ = InsertDropped(field, drop.Source, offset, effect is TransferEffects.Move);
        return effect;
    }

    private async Task InsertDropped(TextFieldElement field, TransferSource source, int offset, bool isMovement)
    {
        var isOwnText = isMovement && _draggedEditor?.Field == field;
        if (await source.ReadText() is not { Length: > 0 } text || !CanUseField(field))
        {
            return;
        }

        Host.Focus(true);
        FocusField(field);
        if (isOwnText)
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
    private bool StartFieldDrag(FieldEditor editor, PointerInput pointer)
    {
        if (pointer is not { ClickCount: 1, Modifiers: InputModifiers.None } || editor.SelectedText.Length == 0 || CurrentPage is not { } page)
        {
            return false;
        }

        var marks = new PageMarks();
        AddMarks(page, marks);
        if (!IsMarked(pointer.Position, page, marks))
        {
            return false;
        }

        _fieldSelectionPress = pointer;
        return true;
    }

    // The result is true if the user has pressed the selected text.
    private bool ContinueFieldDrag(PointerInput pointer)
    {
        if (_fieldSelectionPress is not { } press)
        {
            return false;
        }

        if (IsMovement(press, pointer))
        {
            EndFieldPress();
            _ = DragText();
        }

        return true;
    }

    // The user has clicked the selected text, but did not move it.
    private void CompleteFieldClick()
    {
        if (_fieldSelectionPress is { } press && _fieldEditor is { } editor && FindFieldText() is { } text)
        {
            var position = text.FindPosition(FindPlace(press.Position));
            editor.Select(position.Offset, position);
            ShowTextChange(false);
        }

        _fieldSelectionPress = null;
    }

    private async Task DragText()
    {
        if (_fieldEditor is not { } editor || LoadedDocument is not { } loadedDocument)
        {
            return;
        }

        var text = editor.SelectedText;
        _draggedEditor = editor;
        try
        {
            var effects = editor.IsEditable
                ? TransferEffects.Copy | TransferEffects.Move
                : TransferEffects.Copy;
            var effect = await Host.DragContent(new TransferContent(text), effects);
            if (effect is TransferEffects.Move && LoadedDocument == loadedDocument && _draggedEditor is not null && editor.SelectedText == text)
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
