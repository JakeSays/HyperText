using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom.Tests;

// Defines custom elements that remember every call, such as "x connected" for the element with the
// ID "x".
internal sealed class ElementRecorder
{
    private readonly List<string> _calls = [];

    public CustomElementRegistry Registry { get; } = new();

    // Whether the elements override the method for a new place in the same document.
    public bool HandlesMoves { get; set; }

    // Does something in the middle of a call, after it was recorded.
    public Action<HtmlElement, string>? Reaction { get; set; }

    public void Define(string name, params ImmutableArray<string> observedAttributes)
    {
        var options = new ElementDefinitionOptions
        {
            ObservedAttributes = observedAttributes,
        };
        Define(name, options);
    }

    public void DefineField(string name)
    {
        var options = new ElementDefinitionOptions
        {
            IsFormAssociated = true,
        };
        Define(name, options);
    }

    public void Define(string name, ElementDefinitionOptions options)
    {
        Registry.Define(name, element => new RecordingElement(element, this, name), options);
    }

    public void Record(HtmlElement element, string call)
    {
        _calls.Add($"{element.Id} {call}".TrimStart());
        Reaction?.Invoke(element, call);
    }

    // Returns the calls since the last time, separated by commas.
    public string FlushCalls()
    {
        var calls = string.Join(", ", _calls);
        _calls.Clear();
        return calls;
    }
}
