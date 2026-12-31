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
using HyperText.Controls.Html;
using HyperText.Painting.Display;
using HyperText.Style.Values;

namespace HyperText.Controls.Fields;

// Lets the user choose a color: from a palette, with sliders, or as a hexadecimal number.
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

    // Null if the field only allows opaque colors.
    private readonly Slider? _opacity;

    private readonly TextBox _code = new();

    // Whether the controls adapt to a color that the user has chosen with another one of them.
    private bool _isUpdating;

    // Any color of CSS. If the user has chosen it, the form is "#rrggbb" or "#rrggbbaa".
    public string Value { get; private set; }

    // The user has chosen another color. The popup stays open.
    public event EventHandler? ValueChanged;

    public event EventHandler? Closed
    {
        add => _popup.Closed += value;
        remove => _popup.Closed -= value;
    }

    // The colors of the message replace the usual palette.
    public ColorPopup(Control control, Rect area, string value, bool allowsTransparency, ImmutableArray<string> suggestions, FieldLabels labels)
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

        var sliders = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        AddRow(sliders, labels.Red, _red);
        AddRow(sliders, labels.Green, _green);
        AddRow(sliders, labels.Blue, _blue);
        if (allowsTransparency)
        {
            _opacity = CreateSlider();
            AddRow(sliders, labels.Opacity, _opacity);
        }

        AddRow(sliders, labels.ColorCode, _code);
        var panel = new StackPanel { Margin = new Thickness(Space), Spacing = Space, Children = { palette, _preview, sliders } };
        panel.KeyDown += (_, e) => ProcessKey(e);
        ShowValue();
        _red.ValueChanged += (_, _) => ReadSliders();
        _green.ValueChanged += (_, _) => ReadSliders();
        _blue.ValueChanged += (_, _) => ReadSliders();
        _opacity?.ValueChanged += (_, _) => ReadSliders();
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
        var digits = $"#{color.R:x2}{color.G:x2}{color.B:x2}";
        return color.A == byte.MaxValue
            ? digits
            : $"{digits}{color.A:x2}";
    }

    // Colors that a usual screen cannot display become the closest ones.
    private static Color Parse(string value)
    {
        return FieldColors.Find(value) is { } color
            ? PaintColorConverter.Convert(PaintColor.Create(color))
            : Colors.Black;
    }

    private static Slider CreateSlider()
    {
        const double MinimumWidth = 160;
        return new Slider { Minimum = 0, Maximum = byte.MaxValue, TickFrequency = 1, IsSnapToTickEnabled = true, MinWidth = MinimumWidth };
    }

    private static void AddRow(Grid grid, string label, Control control)
    {
        var row = grid.RowDefinitions.Count;
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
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
            Content = new Border { Background = new SolidColorBrush(Parse(color)), CornerRadius = new CornerRadius(SwatchSpace) },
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
            var opacity = (byte)(_opacity?.Value ?? byte.MaxValue);
            Change(Format(Color.FromArgb(opacity, (byte)_red.Value, (byte)_green.Value, (byte)_blue.Value)));
        }
    }

    // While the user types, the number is incomplete.
    private void ReadCode()
    {
        const int OpaqueDigitCount = 6;
        const int TransparentDigitCount = 8;
        var digits = (_code.Text ?? "").Trim().TrimStart('#');
        var isComplete = digits.Length == OpaqueDigitCount || (_opacity is not null && digits.Length == TransparentDigitCount);
        if (!isComplete || !uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _))
        {
            return;
        }

        // The box also reports the text of this class, and only later. This must not replace a
        // color that is more precise than its number.
        var value = Format(Parse($"#{digits}"));
        if (value != Format(Parse(Value)))
        {
            Change(value);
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
        var color = Parse(Value);
        _preview.Background = new SolidColorBrush(color);
        _red.Value = color.R;
        _green.Value = color.G;
        _blue.Value = color.B;
        _opacity?.Value = color.A;
        if (!_code.IsFocused)
        {
            _code.Text = Format(color);
        }

        _isUpdating = false;
    }
}
