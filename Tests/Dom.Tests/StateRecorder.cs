using System.Collections.Generic;

namespace HyperText.Dom.Tests;

// Collects the IDs of the elements whose state changed.
internal sealed class StateRecorder : DocumentObserver
{
    public List<string> Elements { get; } = [];

    protected internal override void NotifyStateChanged(Element element)
    {
        Elements.Add(element.Id);
    }

    protected internal override void NotifyFocusChanged(Element? previous, Element? current)
    {
        Elements.Add($"{previous?.Id}>{current?.Id}");
    }
}
