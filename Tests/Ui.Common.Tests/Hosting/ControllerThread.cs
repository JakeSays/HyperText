using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace HyperText.Ui.Common.Tests.Hosting;

// Runs a test on a single thread, as a user interface does. Everything that happens after an
// "await" returns to this thread.
internal sealed class ControllerThread : SynchronizationContext
{
    private readonly Channel<Action> _actions = Channel.CreateUnbounded<Action>();

    public static Task Run(Func<Task> test)
    {
        return Task.Run(() => new ControllerThread().Process(test));
    }

    // Work in the background can end after the test. It does not matter anymore then.
    public override void Post(SendOrPostCallback d, object? state)
    {
        _actions.Writer.TryWrite(() => d(state));
    }

    private Task Process(Func<Task> test)
    {
        var previousContext = Current;
        SetSynchronizationContext(this);
        try
        {
            var task = test();
            task.ContinueWith(_ => _actions.Writer.Complete(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
            while (_actions.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                while (_actions.Reader.TryRead(out var action))
                {
                    action();
                }
            }

            return task;
        }
        finally
        {
            SetSynchronizationContext(previousContext);
        }
    }
}
