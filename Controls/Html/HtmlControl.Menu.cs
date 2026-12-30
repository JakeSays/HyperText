using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives.PopupPositioning;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using HyperText.Controls.Menus;
using HyperText.Dom;

namespace HyperText.Controls.Html;

// The context menu
public abstract partial class HtmlControl
{
    /// <summary>The words in the context menu.</summary>
    public MenuLabels MenuLabels { get; } = new();

    /// <summary>
    /// The user opens the context menu. If the host sets <see cref="Control.ContextMenu" /> or <see cref="Control.ContextFlyout" />, that
    /// menu appears in place of the one of this control.
    /// </summary>
    public event EventHandler<MenuOpeningEventArgs>? MenuOpening;

    private static void AcceptMenuRequests()
    {
        ContextRequestedEvent.AddClassHandler<HtmlControl>(static (control, e) =>
        {
            if (!e.Handled && control is { ContextMenu: null, ContextFlyout: null, _loadedDocument: not null })
            {
                e.Handled = true;
                _ = control.OpenMenu(e);
            }
        });
    }

    private async Task OpenMenu(ContextRequestedEventArgs e)
    {
        ShowChanges();

        // The menu key works at the caret.
        var isAtMouse = e.TryGetPosition(this, out var mousePoint);
        var point = isAtMouse
            ? mousePoint
            : FindMenuPoint();
        Focus(NavigationMethod.Unspecified);
        var element = isAtMouse
            ? FindHit(point)?.Element
            : FindMenuElement();
        if (isAtMouse)
        {
            PrepareMenu(point);
        }

        var loadedDocument = _loadedDocument;
        var menu = new MenuFlyout
        {
            Placement = PlacementMode.AnchorAndGravity,
            PlacementAnchor = PopupAnchor.TopLeft,
            PlacementGravity = PopupGravity.BottomRight,
            HorizontalOffset = point.X,
            VerticalOffset = point.Y,
        };
        var word = await FillMenu(new MenuBuilder(menu.Items), element);
        var arguments = new MenuOpeningEventArgs(menu.Items, element, word);
        MenuOpening?.Invoke(this, arguments);
        if (!arguments.Cancel && menu.Items.Count > 0 && _loadedDocument == loadedDocument && TopLevel.GetTopLevel(this) is not null)
        {
            menu.ShowAt(this);
        }
    }

    // The element for a menu that the user opens with the keyboard
    private protected virtual Element? FindMenuElement()
    {
        var node = Document?.Selection.Focus?.Node;
        return node as Element ?? node?.ParentElement;
    }

    // The place for a menu that the user opens with the keyboard
    private protected virtual Point FindMenuPoint()
    {
        return default;
    }

    // Selects what the user has clicked, if this is necessary for the menu.
    private protected virtual void PrepareMenu(Point point)
    {
    }

    // Adds the entries. The result is the misspelled word that they belong to, or null.
    private protected virtual Task<string?> FillMenu(MenuBuilder menu, Element? element)
    {
        AddLinkEntries(menu, element);
        menu.StartGroup();
        var shortcuts = this.GetPlatformSettings()?.HotkeyConfiguration;
        menu.Add(MenuLabels.Copy, () => _ = Copy(), HasSelection, shortcuts?.Copy);
        menu.Add(MenuLabels.SelectAll, SelectAll, true, shortcuts?.SelectAll);
        return Task.FromResult<string?>(null);
    }

    private protected void AddLinkEntries(MenuBuilder menu, Element? element)
    {
        if (element is null || FindLink(element) is not { } link)
        {
            return;
        }

        menu.Add(MenuLabels.OpenLink, () => Activate(link));
        menu.Add(MenuLabels.CopyLinkAddress, () => _ = CopyText(GetAddress(link)));
    }

    private protected async Task CopyText(string text)
    {
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(text);
        }
    }
}
