using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using HyperText.Ui.Avalonia.Html;
using HyperText.Ui.Common.Html;

namespace HyperText.TestApp.Settings;

// The font for text that does not have one, and the limits
internal sealed class SettingsWindow : Window
{
    private const double SpaceSize = 8;
    private const double WindowWidth = 560;
    private const double WindowHeight = 700;
    private const int MaximumFontSize = 200;

    private readonly HtmlControl _control;
    private readonly ComboBox _fontFamily = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly NumericUpDown _fontSize = new() { Minimum = 1, Maximum = MaximumFontSize, FormatString = "0.#" };
    private readonly ScrollViewer _limitArea = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    private LimitForm _limits;

    // The control has other limits now, which only affect the next message.
    public event EventHandler? Applied;

    public SettingsWindow(HtmlControl control)
    {
        _control = control;
        Title = "Settings";
        Width = WindowWidth;
        Height = WindowHeight;
        _limits = new LimitForm(control.Limits);
        _limitArea.Content = _limits;
        _fontFamily.ItemsSource = ListFonts(control.DefaultFontFamily);
        _fontFamily.SelectedItem = control.DefaultFontFamily;
        _fontSize.Value = (decimal)control.DefaultFontSize;
        Content = CreateContent();
    }

    // The current font can be one that is not installed.
    private static List<string> ListFonts(string current)
    {
        var names = FontManager.Current.SystemFonts.Select(static font => font.Name).Append(current).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        names.Sort(StringComparer.OrdinalIgnoreCase);
        return names;
    }

    private DockPanel CreateContent()
    {
        var fontRow = new DockPanel { HorizontalSpacing = SpaceSize, Children = { CreateLabel("Default font"), _fontSize, _fontFamily } };
        DockPanel.SetDock(_fontSize, Dock.Right);
        var applyButton = new Button { Content = "Apply" };
        applyButton.Click += (_, _) => Apply();
        var defaultButton = new Button { Content = "Usual limits" };
        defaultButton.Click += (_, _) => ShowLimits(HtmlLimits.Default);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = SpaceSize, Children = { applyButton, defaultButton } };
        DockPanel.SetDock(fontRow, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        return new DockPanel { Margin = new Thickness(SpaceSize), VerticalSpacing = SpaceSize, Children = { fontRow, buttons, _limitArea } };
    }

    private static TextBlock CreateLabel(string text)
    {
        return new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
    }

    private void ShowLimits(HtmlLimits limits)
    {
        _limits = new LimitForm(limits);
        _limitArea.Content = _limits;
    }

    private void Apply()
    {
        _control.DefaultFontFamily = (string)_fontFamily.SelectedItem!;
        _control.DefaultFontSize = (double)(_fontSize.Value ?? (decimal)_control.DefaultFontSize);
        _control.Limits = _limits.CreateLimits();
        Applied?.Invoke(this, EventArgs.Empty);
    }
}
