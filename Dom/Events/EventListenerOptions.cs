using System.Threading;

namespace HyperText.Dom.Events;

/// <summary>When a listener is called.</summary>
public sealed class EventListenerOptions
{
    /// <summary>
    /// Whether the listener is called on the way down to the target, before the listeners of the
    /// target itself. Otherwise it is called on the way back.
    /// </summary>
    public bool IsCapture { get; }

    /// <summary>Whether the listener is removed when its first event arrives.</summary>
    public bool IsOnce { get; }

    /// <summary>
    /// Whether <see cref="Event.PreventDefault" /> does nothing in the listener, so that scrolling
    /// does not have to wait for it. Null means false, except for the touch and wheel events of a
    /// whole document.
    /// </summary>
    public bool? IsPassive { get; }

    /// <summary>
    /// Removes the listener. It has to be canceled on the thread that uses the document.
    /// </summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Creates the options.</summary>
    /// <param name="isCapture">
    /// Whether the listener is called on the way down to the target.
    /// </param>
    /// <param name="isOnce">Whether the listener is removed when its first event arrives.</param>
    /// <param name="isPassive">
    /// Whether the listener cannot prevent the default action, or null for the usual rule.
    /// </param>
    /// <param name="cancellationToken">Removes the listener.</param>
    public EventListenerOptions(bool isCapture = false, bool isOnce = false, bool? isPassive = null, CancellationToken cancellationToken = default)
    {
        IsCapture = isCapture;
        IsOnce = isOnce;
        IsPassive = isPassive;
        CancellationToken = cancellationToken;
    }
}
