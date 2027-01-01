using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Fields;

// Displays beside a field what is wrong with its value. The message disappears after some time.
internal sealed class ProblemMessage
{
    private readonly ControllerHost _host;
    private readonly ControllerTimer _timer;
    private ProblemPopup? _popup;

    public ProblemMessage(ControllerHost host)
    {
        _host = host;
        _timer = host.CreateTimer();
        _timer.Tick += Close;
    }

    // The area is that of the field in the control.
    public void Show(ViewRect area, string message)
    {
        Close();
        _popup = new ProblemPopup(message);
        _host.OpenProblem(_popup, area);
        _timer.Interval = _popup.Duration;
        _timer.Start();
    }

    public void Close()
    {
        _timer.Stop();
        _popup?.Close();
        _popup = null;
    }
}
