using System;
using System.Collections.Generic;
using HyperText.Css.Selectors;
using HyperText.Style.Animations.Timelines;

namespace HyperText.Style.Tests.Animations.Timelines;

// A document whose timelines have the positions of the test instead of those of a layout
internal sealed class ScrolledDocument : IDisposable
{
    private readonly StyledDocument _document;
    private readonly Dictionary<string, TimelineState> _states = [];

    // The timelines of the last update, with the ID of their element
    public List<string> Requests { get; } = [];

    public ScrolledDocument(string html)
    {
        _document = new StyledDocument(html, playsAnimations: true);
    }

    public void Dispose()
    {
        _document.Dispose();
    }

    // Changes the position of the timeline of an element. The ID is empty for the window.
    public void Scroll(string id, TimelineState state)
    {
        _states[id] = state;
        Update();
    }

    // Changes how much of a timeline is finished, for a scroll container with 100 pixels.
    public void Scroll(string id, double percentage)
    {
        const double Length = 100;
        Scroll(id, new TimelineState(percentage, Length, 0, Length));
    }

    public void MoveTo(double time)
    {
        _document.MoveTo(time);
        Update();
    }

    public void SetStyle(string id, string style)
    {
        _document.Find(id).SetAttribute("style", style);
        _document.Update();
        Update();
    }

    public string GetValue(string id, string property)
    {
        return _document.GetValue(id, property);
    }

    public string? FindPartValue(string id, CssPseudoElement part, string property)
    {
        return _document.FindPartValue(id, part, property);
    }

    private void Update()
    {
        Requests.Clear();
        _document.Engine.StartFrame();
        while (_document.Engine.Animations.UpdateTimelines(FindState))
        {
            _document.Update();
        }

        _document.Engine.FinishFrame();
    }

    private TimelineState FindState(ScrollTimeline timeline)
    {
        var id = timeline.Kind is TimelineKind.Root
            ? ""
            : timeline.Target.Element.GetAttribute("id") ?? "";
        var request = $"{timeline.Kind} {id} {timeline.Axis}";
        if (!Requests.Contains(request))
        {
            Requests.Add(request);
        }

        return _states.GetValueOrDefault(id);
    }
}
