using System;
using System.Collections.Immutable;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Std.Html.Controls.Fields;

// Lets the user choose a color: from a palette, with three sliders, or as a hexadecimal number.
internal sealed class ColorPopup
{
    private const double Space = 8;
    private const double SwatchSize = 20;
    private const double SwatchSpace = 2;
    private const int PaletteWidth = 10;

    private readonly FieldPopup _popup;
    private readonly string _initialValue;
    private readonly Border _preview = new() { Height = SwatchSize, CornerRadius = new CornerRadius(SwatchSpace) };
    private readonly Slider _red = CreateSlider();
    private readonly Slider _green = CreateSlider();
    private readonly Slider _blue = CreateSlider();
    private readonly TextBox _code = new();

    // Whether the controls adapt to a color that the user has chosen with another one of them.
    private bool _isUpdating;

    // In the form "#rrggbb"
    public string Value { get; private set; }

    // The user has chosen another color. The popup stays open.
    public event EventHandler? ValueChanged;

    public event EventHandler? Closed
    {
        add => _popup.Closed += value;
        remove => _popup.Closed -= value;
    }

    // The colors of the message replace the usual palette. All colors have the form "#rrggbb".
    public ColorPopup(Control control, Rect area, string value, ImmutableArray<string> suggestions, FieldLabels labels)
    {
        Value = value;
        _initialValue = value;
        var palette = new UniformGrid { Columns = PaletteWidth, HorizontalAlignment = HorizontalAlignment.Left };
        var colors = suggestions.IsEmpty
            ? CreatePalette()
            : suggestions;
        foreach (var color in colors)
        {
            palette.Children.Add(CreateSwatch(color));
        }

        var sliders = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto") };
        AddRow(sliders, 0, labels.Red, _red);
        AddRow(sliders, 1, labels.Green, _green);
        AddRow(sliders, 2, labels.Blue, _blue);
        AddRow(sliders, 3, labels.ColorCode, _code);
        var panel = new StackPanel { Margin = new Thickness(Space), Spacing = Space, Children = { palette, _preview, sliders } };
        panel.KeyDown += (_, e) => ProcessKey(e);
        ShowValue();
        _red.ValueChanged += (_, _) => ReadSliders();
        _green.ValueChanged += (_, _) => ReadSliders();
        _blue.ValueChanged += (_, _) => ReadSliders();
        _code.TextChanged += (_, _) => ReadCode();
        _popup = new FieldPopup(control, area, panel, true);
    }

    public void Open()
    {
        _popup.Open();
        _red.Focus(NavigationMethod.Tab);
    }

    public void Close()
    {
        _popup.Close();
    }

    // A row of gray colors, and several rows with the colors of the rainbow
    private static ImmutableArray<string> CreatePalette()
    {
        const double FullCircle = 360;
        const double FirstLightness = 0.3;
        const double LightnessStep = 0.2;
        const int RainbowRowCount = 3;
        var colors = ImmutableArray.CreateBuilder<string>();
        for (var i = 0; i < PaletteWidth; i++)
        {
            colors.Add(Format(HslColor.ToRgb(0, 0, (double)i / (PaletteWidth - 1))));
        }

        for (var row = 0; row < RainbowRowCount; row++)
        {
            for (var i = 0; i < PaletteWidth; i++)
            {
                colors.Add(Format(HslColor.ToRgb(i * FullCircle / PaletteWidth, 1, FirstLightness + (row * LightnessStep))));
            }
        }

        return colors.DrainToImmutable();
    }

    private static string Format(Color color)
    {
        return $"#{color.R:x2}{color.G:x2}{color.B:x2}";
    }

    private static Slider CreateSlider()
    {
        const double MinimumWidth = 160;
        return new Slider { Minimum = 0, Maximum = byte.MaxValue, TickFrequency = 1, IsSnapToTickEnabled = true, MinWidth = MinimumWidth };
    }

    private static void AddRow(Grid grid, int row, string label, Control control)
    {
        var text = new TextBlock { Text = label, Margin = new Thickness(0, 0, Space, 0), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(control, label);
        Grid.SetRow(text, row);
        Grid.SetRow(control, row);
        Grid.SetColumn(control, 1);
        grid.Children.Add(text);
        grid.Children.Add(control);
    }

    private Button CreateSwatch(string color)
    {
        var button = new Button
        {
            Width = SwatchSize,
            Height = SwatchSize,
            MinWidth = 0,
            MinHeight = 0,
            Padding = default,
            Margin = new Thickness(SwatchSpace / 2),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            Content = new Border { Background = new SolidColorBrush(Color.Parse(color)), CornerRadius = new CornerRadius(SwatchSpace) },
        };
        AutomationProperties.SetName(button, color);
        button.Click += (_, _) =>
        {
            Change(color);
            Close();
        };
        return button;
    }

    private void ProcessKey(KeyEventArgs e)
    {
        if (e.Key is Key.Escape)
        {
            // The key returns to the color from before.
            e.Handled = true;
            Change(_initialValue);
            Close();
        }
        else if (e.Key is Key.Enter && e.Source is not Button)
        {
            e.Handled = true;
            Close();
        }
    }

    private void ReadSliders()
    {
        if (!_isUpdating)
        {
            Change(Format(Color.FromRgb((byte)_red.Value, (byte)_green.Value, (byte)_blue.Value)));
        }
    }

    // While the user types, the number is incomplete.
    private void ReadCode()
    {
        const int DigitCount = 6;
        var digits = (_code.Text ?? "").Trim().TrimStart('#');
        if (!_isUpdating
            && digits.Length == DigitCount
            && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var number))
        {
            Change(Format(Color.FromUInt32(number)));
        }
    }

    private void Change(string value)
    {
        if (value == Value)
        {
            return;
        }

        Value = value;
        ShowValue();
        ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ShowValue()
    {
        _isUpdating = true;
        var color = Color.Parse(Value);
        _preview.Background = new SolidColorBrush(color);
        _red.Value = color.R;
        _green.Value = color.G;
        _blue.Value = color.B;
        if (!_code.IsFocused)
        {
            _code.Text = Value;
        }

        _isUpdating = false;
    }
}
