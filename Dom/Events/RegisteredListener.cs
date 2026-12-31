using System;
using System.Threading;

namespace HyperText.Dom.Events;

// A listener together with its options.
internal sealed class RegisteredListener
{
    private CancellationTokenRegistration _registration;

    public string Type { get; }

    public Action<Event> Callback { get; }

    public bool IsCapture { get; }

    public bool IsOnce { get; }

    public bool IsPassive { get; }

    // A listener that another one removes is not called anymore, even if the event is already at
    // this target.
    public bool IsRemoved { get; private set; }

    public RegisteredListener(string type, Action<Event> callback, bool isCapture, bool isOnce, bool isPassive)
    {
        Type = type;
        Callback = callback;
        IsCapture = isCapture;
        IsOnce = isOnce;
        IsPassive = isPassive;
    }

    public bool IsSame(string type, Action<Event> callback, bool isCapture)
    {
        return IsCapture == isCapture && Type == type && Callback == callback;
    }

    public void FollowToken(CancellationToken token, EventListenerList list)
    {
        if (token.CanBeCanceled)
        {
            _registration = token.Register(() => list.Remove(this));
        }
    }

    public void MarkRemoved()
    {
        IsRemoved = true;
        _registration.Dispose();
    }
}
