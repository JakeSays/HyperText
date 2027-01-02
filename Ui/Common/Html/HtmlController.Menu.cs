using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Input;
using HyperText.Ui.Common.Menus;
using HyperText.Ui.Common.Transfer;

namespace HyperText.Ui.Common.Html;

// The context menu
public abstract partial class HtmlController
{
    internal MenuLabels MenuLabels { get; } = new();

    // The user opens the context menu. The point is the place of the mouse, or null for the menu
    // key, which works at the caret.
    internal async Task OpenMenu(ViewPoint? mousePoint)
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

    /// <summary>Adds the entries to the context menu before the user sees it.</summary>
    /// <param name="menu">The menu, which is empty at the start.</param>
    /// <param name="element">The element under the mouse or beside the caret, or null.</param>
    /// <returns>The misspelled word that the entries belong to, or null.</returns>
    protected virtual Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        AddLinkEntries(menu, element);
        menu.StartGroup();
        menu.Add(MenuLabels.Copy, () => _ = Copy(), HasSelection, ShortcutKind.Copy);
        menu.Add(MenuLabels.SelectAll, SelectAll, true, ShortcutKind.SelectAll);
        return Task.FromResult<string?>(null);
    }

    /// <summary>
    /// Adds the entries for opening and copying a link. If the element is not inside a link,
    /// nothing happens.
    /// </summary>
    /// <param name="menu">The menu.</param>
    /// <param name="element">The element under the mouse or beside the caret, or null.</param>
    protected void AddLinkEntries(MenuBuilder menu, Element? element)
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
