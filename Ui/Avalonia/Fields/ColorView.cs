using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Input;

namespace HyperText.Ui.Avalonia.Fields;

// Displays a palette, a slider for each channel, and a text box for the hexadecimal number.
internal sealed class ColorView
{
    private const double Space = 8;
    private const double SwatchSize = 20;
    private const double SwatchSpace = 2;

    private readonly ColorPopup _popup;
    private readonly StackPanel _panel = new() { Margin = new Thickness(Space), Spacing = Space };
    private readonly Border _preview = new() { Height = SwatchSize, CornerRadius = new CornerRadius(SwatchSpace) };
    private readonly Slider _red = CreateSlider();
    private readonly Slider _green = CreateSlider();
    private readonly Slider _blue = CreateSlider();

    // Null if the field only allows opaque colors.
    private readonly Slider? _opacity;

    private readonly TextBox _code = new();

    // Whether the controls adapt to a color that the user has chosen with another one of them.
    private bool _isUpdating;

    public ColorView(ColorPopup popup)
    {
        _popup = popup;
        var labels = popup.Labels;
        var palette = new UniformGrid { Columns = ColorPopup.PaletteWidth, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var color in popup.Palette)
        {
            palette.Children.Add(CreateSwatch(color));
        }

        var sliders = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        AddRow(sliders, labels.Red, _red);
        AddRow(sliders, labels.Green, _green);
        AddRow(sliders, labels.Blue, _blue);
        if (popup.AllowsTransparency)
        {
            _opacity = CreateSlider();
            AddRow(sliders, labels.Opacity, _opacity);
        }

        AddRow(sliders, labels.ColorCode, _code);
        _panel.Children.Add(palette);
        _panel.Children.Add(_preview);
        _panel.Children.Add(sliders);
        _panel.KeyDown += (_, e) => e.Handled = popup.ProcessKey((InputKey)e.Key, e.Source is Button) || e.Handled;
        ShowValue();
        popup.ValueChanged += (_, _) => ShowValue();
        _red.ValueChanged += (_, _) => ReadSliders();
        _green.ValueChanged += (_, _) => ReadSliders();
        _blue.ValueChanged += (_, _) => ReadSliders();
        _opacity?.ValueChanged += (_, _) => ReadSliders();
        _code.TextChanged += (_, _) => popup.ChangeCode(_code.Text ?? "");
    }

    public void Open(Control control, Rect area)
    {
        PopupWindow.Open(_popup, control, area, _panel, true);
        _red.Focus(NavigationMethod.Tab);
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

    private static SolidColorBrush CreateBrush(string value)
    {
        return new SolidColorBrush(ToolkitConverter.Convert(ColorPopup.FindColor(value)));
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
            Content = new Border { Background = CreateBrush(color), CornerRadius = new CornerRadius(SwatchSpace) },
        };
        AutomationProperties.SetName(button, color);
        button.Click += (_, _) => _popup.ChooseColor(color);
        return button;
    }

    private void ReadSliders()
    {
        if (!_isUpdating)
        {
            var opacity = (byte)(_opacity?.Value ?? byte.MaxValue);
            var color = Color.FromArgb(opacity, (byte)_red.Value, (byte)_green.Value, (byte)_blue.Value);
            _popup.ChangeColor(ToolkitConverter.Convert(color));
        }
    }

    private void ShowValue()
    {
        _isUpdating = true;
        var color = _popup.Color;
        _preview.Background = CreateBrush(_popup.Value);
        _red.Value = color.R;
        _green.Value = color.G;
        _blue.Value = color.B;
        _opacity?.Value = color.A;
        if (!_code.IsFocused)
        {
            _code.Text = _popup.Code;
        }

        _isUpdating = false;
    }
}
