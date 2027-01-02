using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;

namespace HyperText.Ui.Common.Editor;

// The context menu
public partial class EditorController
{
    private protected override ViewPoint FindMenuPoint()
    {
        return LastCaretBounds.BottomLeft;
    }

    // A click outside the selection moves the caret, or selects a picture.
    private protected override void PrepareMenu(ViewPoint point)
    {
        if (_editor is not { Session: { } session } || SelectPicture(point) || FindSelectablePosition(point, false) is not { } position)
        {
            return;
        }

        var isSelected = session.FindCells() is { } cells
            ? cells.Contains(position.Node)
            : !session.IsCollapsed && session.Start.CompareTo(position) <= 0 && session.End.CompareTo(position) >= 0;
        if (!isSelected)
        {
            session.SetCaret(position);
            ReportSelection();
        }
    }

    /// <summary>
    /// Adds the entries for spelling, links, the clipboard, tables and the selection to the context
    /// menu.
    /// </summary>
    /// <param name="menu">The menu, which is empty at the start.</param>
    /// <param name="element">The element under the mouse or beside the caret, or null.</param>
    /// <returns>The misspelled word that the entries belong to, or null.</returns>
    protected override async Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        var word = await AddSpellingEntries(menu);
        menu.StartGroup();
        AddLinkEntries(menu, element);
        if (_editor?.Session is { } session && session.FindLink(session.Start.Node) is not null)
        {
            menu.Add(MenuLabels.RemoveLink, () => Execute(EditCommands.RemoveLink));
        }

        menu.StartGroup();
        menu.Add(MenuLabels.Cut, () => _ = Cut(), HasSelection, ShortcutKind.Cut);
        menu.Add(MenuLabels.Copy, () => _ = Copy(), HasSelection, ShortcutKind.Copy);
        menu.Add(MenuLabels.Paste, () => _ = Paste(), true, ShortcutKind.Paste);
        menu.Add(MenuLabels.PasteAsPlainText, () => _ = PasteAsPlainText());
        if (State?.Table is not null)
        {
            menu.StartGroup();
            AddTableMenu(menu.AddMenu(MenuLabels.Table));
        }

        menu.StartGroup();
        menu.Add(MenuLabels.SelectAll, SelectAll, true, ShortcutKind.SelectAll);
        return word;
    }

    private void AddTableMenu(MenuBuilder menu)
    {
        const int PartCount = 2;
        menu.Add(MenuLabels.InsertRowAbove, () => Execute(EditCommands.InsertRowAbove));
        menu.Add(MenuLabels.InsertRowBelow, () => Execute(EditCommands.InsertRowBelow));
        menu.Add(MenuLabels.InsertColumnBefore, () => Execute(EditCommands.InsertColumnBefore));
        menu.Add(MenuLabels.InsertColumnAfter, () => Execute(EditCommands.InsertColumnAfter));
        menu.StartGroup();
        menu.Add(MenuLabels.MergeCells, () => Execute(EditCommands.MergeCells), CanExecute(EditCommands.MergeCells));
        menu.Add(MenuLabels.UnmergeCells, () => Execute(EditCommands.UnmergeCells), CanExecute(EditCommands.UnmergeCells));
        menu.Add(MenuLabels.SplitIntoColumns, () => Execute(EditCommands.SplitCells(1, PartCount)));
        menu.Add(MenuLabels.SplitIntoRows, () => Execute(EditCommands.SplitCells(PartCount, 1)));
        menu.StartGroup();
        menu.Add(MenuLabels.DeleteRows, () => Execute(EditCommands.DeleteRows));
        menu.Add(MenuLabels.DeleteColumns, () => Execute(EditCommands.DeleteColumns));
        menu.Add(MenuLabels.DeleteTable, () => Execute(EditCommands.DeleteTable));
    }
}
