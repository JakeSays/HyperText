using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Html;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Editor;

// The caret
internal partial class EditorController
{
    private readonly BlinkingCaret _blinkingCaret;

    // The caret at the place where the user would drop something, or null
    private DisplayList? _dropList;

    // After an edit, the new place of the caret is only known after the layout.
    private bool _showsCaretAfterLayout;

    private protected override DomPosition? FindSelectablePosition(ViewPoint point, bool isStart)
    {
        if (CreateMover() is not { } mover || FindHit(point)?.FindPosition() is not { } position)
        {
            return null;
        }

        var caret = mover.CreatePosition(position, FindPlace(point));
        RememberCaret(caret);
        return caret.Position;
    }

    // The control only displays an arrow where the user can click something.
    private protected override void ShowPointer(PageHit hit, InputModifiers modifiers)
    {
        if (ActivatesLinks(modifiers))
        {
            base.ShowPointer(hit, modifiers);
        }
        else
        {
            Host.ShowPointer(PointerShape.Text);
        }
    }

    private protected override ContentTree? FindContentTree()
    {
        return _editor?.Session.Tree;
    }

    // Finds the caret on the page, and draws it if the user should see it.
    private void UpdateCaret()
    {
        var place = FindCaret() is { } caret
            ? CreateFinder()?.Find(caret)
            : null;
        _blinkingCaret.Move(CurrentPage, place, _editor is { HasComposition: true });
        UpdatePicture();
        Host.ReportCaret();
    }

    private protected override void ShowCaret()
    {
        if (_blinkingCaret.List is not null)
        {
            ShowPlace(_blinkingCaret.Node, FindBounds(_blinkingCaret.PageRect));
        }
    }

    private void RestartBlinking()
    {
        ShowCompleteLines();
        UpdateCaret();
        if (Host.IsFocused)
        {
            _blinkingCaret.Restart();
        }
        else
        {
            _blinkingCaret.Stop();
        }
    }

    // A message can cut off long lines and display an ellipsis, but not in the block that the user
    // works in.
    private void ShowCompleteLines()
    {
        var focus = Document?.Selection.Focus?.Node;
        var block = focus is null
            ? null
            : FindContentTree()?.FindBlock(focus);
        if (LoadedDocument?.ChangeCaretElement(block) is true)
        {
            UpdatePage();
        }
    }

    private void UpdateTopList()
    {
        // The place for the dragged content is more important, and does not blink.
        var caret = Document?.Selection.IsCollapsed is true && Host.IsFocused
            ? _blinkingCaret.VisibleList
            : null;
        TopList = _dropList ?? caret;
    }
}
