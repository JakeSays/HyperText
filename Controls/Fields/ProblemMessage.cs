using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace HyperText.Controls.Fields;

// Tells the user beside a field what is wrong with its value. The message disappears after some time.
internal sealed class ProblemMessage
{
    private readonly DispatcherTimer _timer = new();
    private FieldPopup? _popup;

    public bool IsOpen => _popup is not null;

    public ProblemMessage()
    {
        _timer.Tick += (_, _) => Close();
    }

    public void Show(Control control, Rect area, string message)
    {
        const double MaximumWidth = 320;
        const double Space = 8;
        Close();
        var text = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = MaximumWidth,
            Margin = new Thickness(Space),
        };
        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Assertive);
        _popup = new FieldPopup(control, area, text, false);
        _popup.Open();
        _timer.Interval = FindDuration(message);
        _timer.Start();
    }

    public void Close()
    {
        _timer.Stop();
        _popup?.Close();
        _popup = null;
    }

    // As in Chrome, a long message stays longer.
    private static TimeSpan FindDuration(string message)
    {
        const int MinimumMilliseconds = 5000;
        const int MillisecondsPerLetter = 50;
        return TimeSpan.FromMilliseconds(int.Max(MinimumMilliseconds, message.Length * MillisecondsPerLetter));
    }
}
