using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

/// <summary>
/// The properties of a custom element that a <see cref="CustomElementRegistry" /> has to know.
/// </summary>
public sealed class ElementDefinitionOptions
{
    /// <summary>
    /// The tag that the definition extends, such as <c>button</c>. The elements then have this tag
    /// and the name of the definition in the <c>is</c> attribute. Null means that the name itself
    /// is the tag.
    /// </summary>
    public string? Extends { get; set; }

    /// <summary>
    /// The attributes, by their unprefixed name, that
    /// <see cref="CustomElement.OnAttributeChanged" /> reports. The usual list is empty.
    /// </summary>
    public ImmutableArray<string> ObservedAttributes { get; set; } = [];

    /// <summary>
    /// Whether the elements are form fields. A form then lists and submits them, a label can belong
    /// to them, and <see cref="ElementInternals" /> has their value.
    /// </summary>
    public bool IsFormAssociated { get; set; }

    /// <summary>Whether the elements cannot have a shadow root.</summary>
    public bool ForbidsShadowRoot { get; set; }

    /// <summary>
    /// Whether <see cref="HtmlElement.AttachInternals" /> is an error for the elements.
    /// </summary>
    public bool ForbidsInternals { get; set; }

    /// <summary>Creates options with the default values.</summary>
    public ElementDefinitionOptions()
    {
    }
}
