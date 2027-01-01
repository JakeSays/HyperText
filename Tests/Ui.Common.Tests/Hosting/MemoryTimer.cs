using System;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Tests.Hosting;

// A timer that depends on the clock of the test
internal sealed class MemoryTimer : ControllerTimer
{
    private readonly MemoryHost _host;

    public override TimeSpan Interval { get; set; }

    // When the timer ticks the next time, or null while it does not run
    public TimeSpan? NextTime { get; private set; }

    public MemoryTimer(MemoryHost host, TimeSpan interval)
    {
        _host = host;
        Interval = interval;
    }

    public override void Start()
    {
        NextTime ??= _host.Time + Interval;
    }

    public override void Stop()
    {
        NextTime = null;
    }

    public void Run()
    {
        NextTime += Interval;
        ReportTick();
    }
}
