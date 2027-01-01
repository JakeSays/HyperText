using System;

namespace HyperText.Ui.Common.Hosting;

// A timer that runs on the thread of the control. It repeats until it is stopped.
internal abstract class ControllerTimer
{
    public abstract TimeSpan Interval { get; set; }

    public event Action? Tick;

    // A timer that already runs goes on as before.
    public abstract void Start();

    public abstract void Stop();

    // The toolkit calls this each time the interval is over.
    public void ReportTick()
    {
        Tick?.Invoke();
    }
}
