using System;
using System.Collections.Generic;
using Avalonia;

namespace HyperText.Ui.Avalonia.Hosting;

// Connects the properties of a control with the settings of its controller.
internal sealed class SettingMap<TControl>
    where TControl : AvaloniaObject
{
    private readonly Dictionary<AvaloniaProperty, Action<TControl>> _actions = [];

    // The action copies the current value of the property to the controller.
    public void Add(AvaloniaProperty property, Action<TControl> copy)
    {
        _actions.Add(property, copy);
    }

    public void CopyAll(TControl control)
    {
        foreach (var copy in _actions.Values)
        {
            copy(control);
        }
    }

    // Does nothing if the controller does not have a setting for the property.
    public void Copy(TControl control, AvaloniaProperty property)
    {
        if (_actions.TryGetValue(property, out var copy))
        {
            copy(control);
        }
    }
}
