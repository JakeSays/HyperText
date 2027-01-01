using System;
using Avalonia.Threading;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Avalonia.Hosting;

// A timer of Avalonia for a controller
internal sealed class DispatcherControllerTimer : ControllerTimer
{
    private readonly DispatcherTimer _timer;

    public override TimeSpan Interval
    {
        get => _timer.Interval;
        set => _timer.Interval = value;
    }

    public DispatcherControllerTimer(TimeSpan interval)
    {
        _timer = new DispatcherTimer { Interval = interval };
        _timer.Tick += (_, _) => ReportTick();
    }

    public override void Start()
    {
        _timer.Start();
    }

    public override void Stop()
    {
        _timer.Stop();
    }
}
