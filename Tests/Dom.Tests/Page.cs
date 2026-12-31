using System.Collections.Generic;
using System.Threading;
using HyperText.Dom.Events;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Dom.Tests;

// A document from markup, with short ways to work with its elements.
internal sealed class Page
{
    public Document Document { get; }

    public RecordingHost Host { get; } = new();

    // The events that happened, such as "click x", in the order in which the document sees them on
    // their way down.
    public List<string> Events { get; } = [];

    public Page(string body)
    {
        var parser = new HtmlParser(new HtmlParserOptions());
        Document = parser.ParseDocument($"<!DOCTYPE html><body>{body}", CancellationToken.None).Document;
        Document.Uri = "https://example.com/page?old#place";
        Document.Host = Host;
    }

    public TElement FindElement<TElement>(string id = "x")
        where TElement : Element
    {
        return Assert.IsType<TElement>(Document.FindElementById(id), false);
    }

    public Element FindElement(string id = "x")
    {
        return FindElement<Element>(id);
    }

    // Records events of these types from now on.
    public void Record(params string[] types)
    {
        var options = new EventListenerOptions(isCapture: true);
        foreach (var type in types)
        {
            Document.AddEventListener(type, RecordEvent, options);
        }
    }

    // Returns the events since the last call, separated by commas, after everything that waits has
    // happened.
    public string FlushEvents()
    {
        Document.Microtasks.Run();
        var events = string.Join(", ", Events);
        Events.Clear();
        return events;
    }

    private void RecordEvent(Event dispatchedEvent)
    {
        var description = dispatchedEvent.Target is Element { Id: not "" } element
            ? $"{dispatchedEvent.Type} {element.Id}"
            : dispatchedEvent.Type;
        Events.Add(description);
    }
}
