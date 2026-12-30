using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace HyperText.TestApp.Messages;

// Shows the time of each stage for the current message.
internal sealed class TimePanel : DockPanel
{
    private const double SpaceSize = 8;

    private readonly Control _viewer;
    private readonly Button _button = new() { Content = "Measure", IsEnabled = false, Margin = new Thickness(SpaceSize) };
    private readonly TextBox _times = new() { IsReadOnly = true, AcceptsReturn = true, FontFamily = FontFamily.Parse("monospace") };

    private OpenedMessage? _message;

    // The times are for the current size of the viewer.
    public TimePanel(Control viewer)
    {
        _viewer = viewer;
        SetDock(_button, Dock.Top);
        Children.AddRange([_button, _times]);
        _button.Click += async (_, _) => await Measure();
    }

    public void ChangeMessage(OpenedMessage message)
    {
        _message = message;
        _times.Text = "";
        _button.IsEnabled = true;
    }

    private async Task Measure()
    {
        const int UsualWidth = 800;
        const int Height = 600;
        if (_message is not { } message)
        {
            return;
        }

        var width = _viewer.Bounds.Width > 0
            ? (int)_viewer.Bounds.Width
            : UsualWidth;
        _button.IsEnabled = false;
        _times.Text = "Measuring…";
        var text = await Task.Run(() => new StageTimes(message, width, Height).Measure(CancellationToken.None));
        _button.IsEnabled = true;

        // The user can open another message in the meantime.
        if (_message == message)
        {
            _times.Text = text;
        }
    }
}
