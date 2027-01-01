using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using HyperText.Ui.Avalonia.Hosting;
using HyperText.Ui.Common.Fields;

namespace HyperText.Ui.Avalonia.Fields;

// Displays a calendar, lists for a time, or both.
internal sealed class DateView
{
    private const double Space = 8;

    private readonly DatePopup _popup;
    private readonly StackPanel _panel = new() { Margin = new Thickness(Space), Spacing = Space };

    // Null for a field that only contains a time
    private readonly DateCalendar? _calendar;

    // Null for a field that only contains a date
    private readonly TimeLists? _times;

    public DateView(DatePopup popup)
    {
        _popup = popup;
        var choices = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Space };
        if (popup.HasCalendar)
        {
            _calendar = new DateCalendar(popup);
            _calendar.DayChanged += day => popup.ChooseDay(day, _times?.Time ?? default);
            choices.Children.Add(_calendar.Control);
        }

        if (popup.HasTime)
        {
            _times = new TimeLists(popup);
            _times.TimeChanged += popup.ChooseTime;
            choices.Children.Add(_times.Content);
        }

        var clearButton = new Button { Content = popup.Labels.ClearDate };
        clearButton.Click += (_, _) => popup.Clear();
        var currentButton = new Button
        {
            Content = popup.CurrentLabel,
            HorizontalAlignment = HorizontalAlignment.Right,
            IsEnabled = popup.AllowsCurrent,
        };
        currentButton.Click += (_, _) => popup.ChooseCurrent();
        _panel.Children.Add(choices);
        _panel.Children.Add(new DockPanel { Children = { clearButton, currentButton } });
        _panel.AddHandler(InputElement.KeyDownEvent, (_, e) => ProcessKey(e), RoutingStrategies.Tunnel);
    }

    public void Open(Control control, Rect area)
    {
        PopupWindow.Open(_popup, control, area, _panel, true);
        if (_calendar is not null)
        {
            _calendar.Control.Focus(NavigationMethod.Tab);
        }
        else
        {
            _times?.Focus();
        }
    }

    private void ProcessKey(KeyEventArgs e)
    {
        var input = ToolkitConverter.Convert(e);
        if (_popup.ProcessKey(input.Key, e.Source is Button))
        {
            e.Handled = true;
        }
        else if (_calendar is { Control.IsKeyboardFocusWithin: true })
        {
            e.Handled = _calendar.ProcessKey(input);
        }
    }
}
