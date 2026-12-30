using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace HyperText.TestApp.Editor;

// A small window below a button of the toolbar, with some fields and buttons
internal abstract class FlyoutForm : Flyout
{
    private const double SpaceSize = 8;
    private const double FieldWidth = 300;

    private readonly StackPanel _panel = new() { Spacing = SpaceSize };

    protected FlyoutForm()
    {
        Content = _panel;
        Opened += (_, _) => Update();
    }

    // Fills the fields when the user opens the form.
    protected abstract void Update();

    protected TextBox AddField(string label, Action confirm)
    {
        var field = new TextBox { PlaceholderText = label, Width = FieldWidth };
        field.KeyDown += (_, e) =>
        {
            if (e.Key is Key.Enter)
            {
                e.Handled = true;
                confirm();
            }
        };
        Add(field);
        return field;
    }

    protected NumericUpDown CreateNumber(string label, double maximum)
    {
        return new NumericUpDown { PlaceholderText = label, Minimum = 1, Maximum = (decimal)maximum, FormatString = "0" };
    }

    protected Button CreateButton(string label, Action action)
    {
        var button = new Button { Content = label, HorizontalAlignment = HorizontalAlignment.Stretch };
        button.Click += (_, _) => action();
        return button;
    }

    protected void AddRow(params ReadOnlySpan<Control> controls)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = SpaceSize };
        foreach (var control in controls)
        {
            row.Children.Add(control);
        }

        Add(row);
    }

    protected void Add(Control control)
    {
        _panel.Children.Add(control);
    }
}
