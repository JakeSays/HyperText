using System;
using System.Collections.Immutable;
using Avalonia.Input;
using Avalonia.VisualTree;
using HyperText.Controls.Fields;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Fields;
using HyperText.Painting.Pages;
using HyperText.Style;

namespace HyperText.Controls.Viewer;

// Choosing options in lists. A list with a single visible option opens a popup, and all others
// display their options in the message.
public sealed partial class HtmlViewer
{
    private readonly TypeAhead _typeAhead = new();

    // The open list of the current field, or null
    private ListPopup? _listPopup;

    // The choice in the list that the user has worked with last, or null
    private OptionSelector? _optionSelector;

    private static bool IsMenu(SelectElement select)
    {
        return select.DisplaySize == 1;
    }

    private static OptionElement? FindOption(PageHit hit, SelectElement select)
    {
        for (Node? node = hit.Element; node is not null && node != select; node = node.GetComposedParent())
        {
            if (node is OptionElement option)
            {
                return option;
            }
        }

        return null;
    }

    private void PressList(SelectElement select, PageHit hit, PointerPressedEventArgs e)
    {
        if (IsMenu(select))
        {
            OpenList(select);
        }
        else if (FindOption(hit, select) is { IsActuallyDisabled: false } option)
        {
            var extends = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            var toggles = this.GetPlatformSettings()?.HotkeyConfiguration is { } shortcuts && e.KeyModifiers.HasFlag(shortcuts.CommandModifiers);

            // The event follows when the user releases the button.
            ChangeOptions(FindSelector(select), selector => selector.Press(option, extends, toggles), false);
        }
    }

    // The result is true if the user presses a list with visible options.
    private bool ContinueListDrag(PointerEventArgs e)
    {
        if (_pressedField is not SelectElement select || IsMenu(select))
        {
            return false;
        }

        if (_optionSelector is { } selector
            && FindHit(e.GetPosition(this)) is { } hit
            && FindOption(hit, select) is { IsActuallyDisabled: false } option
            && option != selector.Current)
        {
            ChangeOptions(selector, selector => selector.Drag(option), false);
        }

        return true;
    }

    private void ReleaseList(SelectElement select)
    {
        if (!IsMenu(select) && _optionSelector is { } selector && selector.Select == select)
        {
            ChangeOptions(selector, static _ => { }, true);
        }
    }

    private void OpenList(SelectElement select)
    {
        CloseList();
        _typeAhead.Reset();
        if (LoadedDocument is { } loadedDocument)
        {
            var current = select.SelectedOptions[0] as OptionElement;
            ShowList(select, ListChoice.FindAll(select, loadedDocument.Styles), current, select.IsMultiple, option => ChooseInPopup(select, option));
        }
    }

    private void ShowList(HtmlElement field, ImmutableArray<ListChoice> choices, OptionElement? current, bool isMultiple, Action<OptionElement> choose)
    {
        if (choices.IsEmpty || FindStopBounds(new StyleTarget(field)) is not { } bounds)
        {
            return;
        }

        var fontSize = (field.RenderingData as ElementStyle)?.Style.Font.FontSize / GetScaling();
        var popup = new ListPopup(this, bounds, fontSize ?? DefaultFontSize, choices, current, isMultiple);
        popup.Chosen += choose;
        popup.Closed += (_, _) =>
        {
            if (_listPopup == popup)
            {
                _listPopup = null;
            }

            Peer?.ScheduleUpdate();
        };
        _listPopup = popup;
        _popupField = field;
        popup.Open();
        Peer?.ScheduleUpdate();
    }

    private void CloseList()
    {
        var popup = _listPopup;
        _listPopup = null;
        popup?.Close();
    }

    // A list with several choices stays open, so that the user can go on.
    private void ChooseInPopup(SelectElement select, OptionElement option)
    {
        if (!select.Contains(option))
        {
            // The host has removed the option while the list was open.
            CloseList();
            return;
        }

        if (select.IsMultiple)
        {
            ChangeOptions(FindSelector(select), selector => selector.Press(option, false, true), true);
            _listPopup?.UpdateMarks();
            return;
        }

        CloseList();
        ChangeOptions(FindSelector(select), selector => selector.Choose(option), true);
    }

    private OptionSelector FindSelector(SelectElement select)
    {
        if (_optionSelector is null || _optionSelector.Select != select || _optionSelector.IsOutdated)
        {
            _optionSelector = new OptionSelector(select);
        }

        return _optionSelector;
    }

    private void ChangeOptions(OptionSelector selector, Action<OptionSelector> action, bool isComplete)
    {
        UseField(() =>
        {
            action(selector);
            if (isComplete)
            {
                selector.Complete();
            }

            // The other options already look different when they are on.
            var markedOption = selector.IsMovingOnly
                ? selector.Current
                : null;
            LoadedDocument?.Styles.ChangeCurrentOption(markedOption);
        });
        if (!IsMenu(selector.Select) && selector.Current is { } option && FindStopBounds(new StyleTarget(option)) is { } bounds)
        {
            ShowPlace(CurrentPage?.Text.FindBox(option), bounds, 0);
        }
    }

    // While the list is open, all keys belong to it. The letters arrive later as text.
    private bool ProcessPopupKey(ListPopup popup, SelectElement select, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                CloseList();
                return true;
            case Key.Enter:
                if (popup.Current is { } option)
                {
                    ChooseInPopup(select, option);
                }

                return true;
            case Key.Tab:
                if (!select.IsMultiple && popup.Current is { } lastOption)
                {
                    ChooseInPopup(select, lastOption);
                }

                CloseList();
                return ProcessFocusKey(e);
            default:
                return popup.Move(e.Key);
        }
    }

    private bool ProcessListKey(SelectElement select, KeyEventArgs e)
    {
        var isPlain = e.KeyModifiers is KeyModifiers.None;
        var isMenu = IsMenu(select);
        var opensList = e.Key switch
        {
            Key.F4 => isPlain,
            Key.Up or Key.Down => e.KeyModifiers is KeyModifiers.Alt,

            // Within a word, this is a letter like all others.
            Key.Space => isPlain && !_typeAhead.IsActive,
            _ => false,
        };
        if (isMenu && opensList)
        {
            OpenList(select);
            return true;
        }

        if (e.Key is Key.Enter && isPlain)
        {
            SubmitByEnter(select);
            return true;
        }

        if (this.GetPlatformSettings()?.HotkeyConfiguration is not { } shortcuts || e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            return false;
        }

        if (!isMenu && select.IsMultiple)
        {
            if (Matches(shortcuts.SelectAll, e))
            {
                ChangeOptions(FindSelector(select), static selector => selector.SelectAll(), true);
                return true;
            }

            if (e.Key is Key.Space && FindSelector(select).IsMovingOnly)
            {
                ChangeOptions(FindSelector(select), static selector => selector.Toggle(), true);
                return true;
            }
        }

        // In a closed list, the user does not see in which direction the options are.
        var key = e.Key switch
        {
            Key.Left when isMenu => Key.Up,
            Key.Right when isMenu => Key.Down,
            _ => e.Key,
        };
        if (key is not (Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End))
        {
            return false;
        }

        var extends = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var movesOnly = e.KeyModifiers.HasFlag(shortcuts.CommandModifiers);
        int? pageSize = isMenu
            ? null
            : int.Max(1, select.DisplaySize - 1);
        ChangeOptions(FindSelector(select), selector => selector.Move(key, extends, movesOnly, pageSize), true);
        return true;
    }

    // Goes to the next option that starts with the letters that the user types.
    private void SearchOption(SelectElement select, string text)
    {
        if (_listPopup is { } popup)
        {
            popup.Search(text, _typeAhead);
            return;
        }

        var selector = FindSelector(select);
        var options = selector.FindOptions();
        var current = selector.Current is { } currentOption
            ? options.IndexOf(currentOption)
            : -1;
        if (_typeAhead.Find(text, options.ConvertAll(ListChoice.FindText), current) is { } index)
        {
            ChangeOptions(selector, selector => selector.Choose(options[index]), true);
        }
    }
}
