using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Editing.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Common.Viewer;

// The context menu
internal sealed partial class ViewerController
{
    private protected override Element? FindMenuElement()
    {
        return FocusedElement ?? base.FindMenuElement();
    }

    private protected override ViewPoint FindMenuPoint()
    {
        if (_fieldEditor is not null)
        {
            return LastCaretBounds.BottomLeft;
        }

        return FocusedTarget is { } target && FindStopBounds(target) is { } bounds
            ? bounds.BottomLeft
            : base.FindMenuPoint();
    }

    // The entries for a text field relate to its text, so it needs the focus. A click outside
    // the selected text moves the caret.
    private protected override void PrepareMenu(ViewPoint point)
    {
        if (FindHit(point) is not { } hit || FindField(hit) is not { IsActuallyDisabled: false } field || !FieldText.IsTextField(field))
        {
            return;
        }

        FocusField(field);
        if (_fieldEditor is { } editor && FindFieldText()?.FindPosition(FindPlace(point)) is { } position)
        {
            var isSelected = editor.HasSelection && editor.Start <= position.Offset && position.Offset <= editor.End;
            if (!isSelected)
            {
                editor.Select(position.Offset, position);
                ShowTextChange(false);
            }
        }
    }

    private protected override Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        if (_fieldEditor is not { } editor || element != editor.Field)
        {
            return base.FillMenu(menu, element);
        }

        var canCopy = editor.SelectedText.Length > 0;
        menu.Add(MenuLabels.Cut, () => _ = CutText(editor), canCopy && editor.IsEditable, ShortcutKind.Cut);
        menu.Add(MenuLabels.Copy, () => _ = Copy(), canCopy, ShortcutKind.Copy);
        menu.Add(MenuLabels.Paste, () => _ = PasteText(editor), editor.IsEditable, ShortcutKind.Paste);
        menu.StartGroup();
        menu.Add(MenuLabels.SelectAll, () => SelectText(editor), editor.Text.Length > 0, ShortcutKind.SelectAll);
        return Task.FromResult<string?>(null);
    }
}
