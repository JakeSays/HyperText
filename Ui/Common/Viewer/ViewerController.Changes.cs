using HyperText.Dom.Elements;
using HyperText.Editing.Fields;
using HyperText.Ui.Common.Html;

namespace HyperText.Ui.Common.Viewer;

// What the viewer remembers about form fields and links, after the host has changed the document
internal sealed partial class ViewerController
{
    // The field that an open list, or the popup for a color or a date, belongs to
    private HtmlElement? _popupField;

    private protected override bool AllowsHostChanges(LoadedDocument loadedDocument)
    {
        return true;
    }

    private protected override void OnContentChanging()
    {
        // The caret and the selection of the text have to fit to the new value.
        _fieldEditor?.Update();
    }

    private protected override void OnContentChanged()
    {
        if (_pressedField is { IsConnected: false } || _resizedElement is { IsConnected: false })
        {
            EndFieldPress();
        }

        if (_popupField is { } field && (!field.IsConnected || !CanUseField(field)))
        {
            ClosePopups();
        }

        FollowFocus();
        ForgetRemovedFields();
        UpdateFocusedLink();
        if (CurrentElement is null && ScrollMarks?.Focus is null)
        {
            Host.ScreenReader?.EndFocus();
        }

        base.OnContentChanged();
    }

    private void ClosePopups()
    {
        _popupField = null;
        CloseList();
        CloseColors();
        CloseDates();
    }

    private void ForgetRemovedFields()
    {
        foreach (var editor in (FieldEditor[])[.. _fieldEditors.Values])
        {
            if (!editor.Field.IsConnected)
            {
                _fieldEditors.Remove(editor.Field);
            }
        }
    }
}
