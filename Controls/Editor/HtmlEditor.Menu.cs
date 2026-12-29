using System.Threading.Tasks;
using Avalonia;
using Avalonia.VisualTree;
using Std.Html.Controls.Menus;
using Std.Html.Dom;
using Std.Html.Editing.Commands;

namespace Std.Html.Controls.Editor;

// The context menu
public sealed partial class HtmlEditor
{
    private protected override Point FindMenuPoint()
    {
        return LastCaretBounds.BottomLeft;
    }

    // A click outside of the selection moves the caret, or selects a picture.
    private protected override void PrepareMenu(Point point)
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

    private protected override async Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        var word = await AddSpellingEntries(menu);
        menu.StartGroup();
        AddLinkEntries(menu, element);
        if (_editor?.Session is { } session && session.FindLink(session.Start.Node) is not null)
        {
            menu.Add(MenuLabels.RemoveLink, () => Execute(EditCommands.RemoveLink));
        }

        menu.StartGroup();
        var shortcuts = this.GetPlatformSettings()?.HotkeyConfiguration;
        menu.Add(MenuLabels.Cut, () => _ = Cut(), HasSelection, shortcuts?.Cut);
        menu.Add(MenuLabels.Copy, () => _ = Copy(), HasSelection, shortcuts?.Copy);
        menu.Add(MenuLabels.Paste, () => _ = Paste(), true, shortcuts?.Paste);
        menu.Add(MenuLabels.PasteAsPlainText, () => _ = PasteAsPlainText());
        if (State?.Table is not null)
        {
            menu.StartGroup();
            AddTableMenu(menu.AddMenu(MenuLabels.Table));
        }

        menu.StartGroup();
        menu.Add(MenuLabels.SelectAll, SelectAll, true, shortcuts?.SelectAll);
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
