using System;
using System.Runtime.ExceptionServices;

namespace HyperText.Dom;

// Runs code of the host, so that an exception in one part does not stop the other parts.
internal struct ErrorCollector
{
    private readonly Action<Exception>? _handler;
    private ExceptionDispatchInfo? _firstError;

    public ErrorCollector(Action<Exception>? handler)
    {
        _handler = handler;
    }

    public void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            if (_handler is not null)
            {
                _handler(exception);
                return;
            }

            _firstError ??= ExceptionDispatchInfo.Capture(exception);
        }
    }

    public readonly void ThrowFirst()
    {
        _firstError?.Throw();
    }
}
