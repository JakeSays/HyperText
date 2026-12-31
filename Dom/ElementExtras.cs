using System.Collections.Generic;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;
using HyperText.Dom.Events;
using HyperText.Dom.Popovers;

namespace HyperText.Dom;

// What only a few elements have. Most elements lack this object, so they stay small.
internal sealed class ElementExtras
{
    public ShadowRoot? ShadowRoot { get; set; }

    // The form that was open when the parser created this form field, if it is not the closest one
    // around the field.
    public FormElement? ParserForm { get; set; }

    // The opposite direction: the fields that the parser connected with this form.
    public HashSet<Element>? ParserFields { get; set; }

    // The attributes that code requested in the form of nodes.
    public List<AttributeNode>? AttributeNodes { get; set; }

    public EventListenerList? Listeners { get; set; }

    // The elements that code connected with this one, for example as its label.
    public ElementReferences? References { get; set; }

    public PopoverState? Popover { get; set; }

    // Whether the method "Click" is running.
    public bool IsClicking { get; set; }

    // Null as long as the attribute itself counts.
    public string? Nonce { get; set; }

    public RegistryAssignment Registry { get; set; }

    // Whether the next property counts, and not the "is" attribute.
    public bool HasOwnIsValue { get; set; }

    public string? IsValue { get; set; }

    public CustomElementData? Custom { get; set; }
}
