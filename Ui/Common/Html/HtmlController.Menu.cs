using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Html;

// The context menu
internal abstract partial class HtmlController
{
    public MenuLabels MenuLabels { get; } = new();

    // The user opens the context menu. The point is the place of the mouse, or null for the menu
    // key, which works at the caret.
    public async Task OpenMenu(ViewPoint? mousePoint)
    {
        ShowChanges();
        var point = mousePoint ?? FindMenuPoint();
        Host.Focus(false);
        var element = mousePoint is null
            ? FindMenuElement()
            : FindHit(point)?.Element;
        if (mousePoint is not null)
        {
            PrepareMenu(point);
        }

        var loadedDocument = _loadedDocument;
        var menu = new MenuBuilder(Host.Shortcuts);
        var word = await FillMenu(menu, element);
        if (_loadedDocument == loadedDocument && Host.IsInWindow)
        {
            Host.ShowMenu(new MenuRequest(point, menu.Entries, element, word));
        }
    }

    // The element for a menu that the user opens with the keyboard
    private protected virtual Element? FindMenuElement()
    {
        var node = Document?.Selection.Focus?.Node;
        return node as Element ?? node?.ParentElement;
    }

    // The place for a menu that the user opens with the keyboard
    private protected virtual ViewPoint FindMenuPoint()
    {
        return default;
    }

    // Selects what the user has clicked, if this is necessary for the menu.
    private protected virtual void PrepareMenu(ViewPoint point)
    {
    }

    // Adds the entries. The result is the misspelled word that they belong to, or null.
    private protected virtual Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        AddLinkEntries(menu, element);
        menu.StartGroup();
        menu.Add(MenuLabels.Copy, () => _ = Copy(), HasSelection, ShortcutKind.Copy);
        menu.Add(MenuLabels.SelectAll, SelectAll, true, ShortcutKind.SelectAll);
        return Task.FromResult<string?>(null);
    }

    private protected void AddLinkEntries(MenuBuilder menu, Element? element)
    {
        if (element is null || FindLink(element) is not { } link)
        {
            return;
        }

        menu.Add(MenuLabels.OpenLink, () => Activate(link));
        menu.Add(MenuLabels.CopyLinkAddress, () => _ = CopyText(GetUri(link)));
    }

    private protected Task CopyText(string text)
    {
        return Host.WriteClipboard(new TransferContent(text));
    }
}
