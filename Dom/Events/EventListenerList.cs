using System;
using System.Collections.Immutable;

namespace HyperText.Dom.Events;

// The listeners of one target in the order in which they were added.
internal sealed class EventListenerList
{
    // Immutable, because listeners can add and remove others while the dispatch goes through the
    // list.
    public ImmutableArray<RegisteredListener> Entries { get; private set; } = [];

    // The result is false if the same listener is there already.
    public bool Add(RegisteredListener listener)
    {
        foreach (var entry in Entries)
        {
            if (entry.IsSame(listener.Type, listener.Callback, listener.IsCapture))
            {
                return false;
            }
        }

        Entries = Entries.Add(listener);
        return true;
    }

    public void Remove(string type, Action<Event> callback, bool isCapture)
    {
        foreach (var entry in Entries)
        {
            if (entry.IsSame(type, callback, isCapture))
            {
                Remove(entry);
                return;
            }
        }
    }

    public void Remove(RegisteredListener listener)
    {
        listener.MarkRemoved();
        Entries = Entries.Remove(listener);
    }
}
