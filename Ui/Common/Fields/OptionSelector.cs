using System.Collections.Generic;
using HyperText.Dom.Elements;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Common.Fields;

// Chooses options in a list, with the mouse and with the keyboard.
internal sealed class OptionSelector
{
    // Chrome moves by this number of options in a closed list.
    private const int ClosedPageSize = 3;

    private readonly SelectElement _select;

    // The options that were on before the user pressed the mouse button. Together with the Control
    // key, the others stay as they are.
    private HashSet<OptionElement> _initialOptions = [];

    // The options after the last event
    private HashSet<OptionElement> _reportedOptions;

    // Where a range of options starts
    private OptionElement? _anchor;

    public SelectElement Select => _select;

    // Whether something else has changed the choice since the last event, for example because the
    // user has reset the form.
    public bool IsOutdated => !FindSelected().SetEquals(_reportedOptions);

    // Whether the last movement did not choose anything, so that the user can choose the option
    // with the Space key.
    public bool IsMovingOnly { get; private set; }

    // The option that the last action has changed. The next key starts there.
    public OptionElement? Current { get; private set; }

    public OptionSelector(SelectElement select)
    {
        _select = select;
        _reportedOptions = FindSelected();
        Current = select.SelectedOptions[0] as OptionElement;
        _anchor = Current;
    }

    // The options that the user can choose
    public List<OptionElement> FindOptions()
    {
        var options = new List<OptionElement>();
        foreach (var element in _select.Options)
        {
            if (element is OptionElement { IsActuallyDisabled: false } option)
            {
                options.Add(option);
            }
        }

        return options;
    }

    // The user presses an option with the mouse. The Shift key extends the choice, and the Control
    // key only changes this option.
    public void Press(OptionElement option, bool extends, bool toggles)
    {
        _initialOptions = FindSelected();
        if (_select.IsMultiple && toggles && !extends)
        {
            option.IsSelected = !option.IsSelected;
            _initialOptions = FindSelected();
            MoveTo(option, true);
            return;
        }

        if (!toggles)
        {
            _initialOptions.Clear();
        }

        MoveTo(option, !_select.IsMultiple || !extends || _anchor is null);
        SelectRange();
    }

    // The user moves the mouse to another option while the button is down.
    public void Drag(OptionElement option)
    {
        if (option != Current)
        {
            MoveTo(option, !_select.IsMultiple);
            SelectRange();
        }
    }

    // Goes to another option with the keyboard. The result is false if the key does not have a
    // meaning here.
    public bool Move(InputKey key, bool extends, bool movesOnly, int? pageSize)
    {
        var options = FindOptions();
        var index = Current is null
            ? -1
            : options.IndexOf(Current);
        var step = pageSize ?? ClosedPageSize;
        var target = key switch
        {
            InputKey.Down => index + 1,
            InputKey.Up => index - 1,
            InputKey.PageDown => index + step,
            InputKey.PageUp => index - step,
            InputKey.Home => 0,
            InputKey.End => options.Count - 1,
            _ => default(int?),
        };
        if (target is null)
        {
            return false;
        }

        if (options.Count > 0)
        {
            Choose(options[int.Clamp(target.Value, 0, options.Count - 1)], extends, movesOnly);
        }

        return true;
    }

    public void Choose(OptionElement option, bool extends = false, bool movesOnly = false)
    {
        IsMovingOnly = movesOnly && _select.IsMultiple;
        _initialOptions.Clear();
        MoveTo(option, !extends || !_select.IsMultiple || _anchor is null);
        if (!IsMovingOnly)
        {
            SelectRange();
        }
    }

    // Changes the current option, but not the others.
    public void Toggle()
    {
        if (Current is { } option)
        {
            option.IsSelected = !option.IsSelected;
            _anchor = option;
        }
    }

    public void SelectAll()
    {
        if (_select.IsMultiple)
        {
            foreach (var option in FindOptions())
            {
                option.IsSelected = true;
            }
        }
    }

    // Reports a complete change. The result is false if the choice is the same as before.
    public bool Complete()
    {
        var options = FindSelected();
        if (options.SetEquals(_reportedOptions))
        {
            return false;
        }

        _reportedOptions = options;
        _select.WasChangedByUser = true;
        _select.ReportChangeByUser();
        return true;
    }

    private void MoveTo(OptionElement option, bool movesAnchor)
    {
        Current = option;
        if (movesAnchor)
        {
            _anchor = option;
        }
    }

    // Everything between the anchor and the current option is on.
    private void SelectRange()
    {
        if (!_select.IsMultiple)
        {
            Current!.IsSelected = true;
            return;
        }

        var options = FindOptions();
        var first = options.IndexOf(_anchor!);
        var last = options.IndexOf(Current!);
        if (first > last)
        {
            (first, last) = (last, first);
        }

        for (var i = 0; i < options.Count; i++)
        {
            var isSelected = (i >= first && i <= last) || _initialOptions.Contains(options[i]);
            if (options[i].IsSelected != isSelected)
            {
                options[i].IsSelected = isSelected;
            }
        }
    }

    private HashSet<OptionElement> FindSelected()
    {
        var options = new HashSet<OptionElement>();
        foreach (var element in _select.SelectedOptions)
        {
            options.Add((OptionElement)element);
        }

        return options;
    }
}
