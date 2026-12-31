using System;
using System.Collections.Immutable;
using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

// An entry of a registry. For a name such as "my-button", both names are equal. For an extension of
// a tag, the local name is the tag.
internal sealed class CustomElementDefinition
{
    public string Name { get; }

    public string LocalName { get; }

    public Func<HtmlElement, CustomElement> Factory { get; }

    public ImmutableHashSet<string> ObservedAttributes { get; }

    public bool IsFormAssociated { get; }

    public bool ForbidsShadowRoot { get; }

    public bool ForbidsInternals { get; }

    public CustomElementDefinition(string name, Func<HtmlElement, CustomElement> factory, ElementDefinitionOptions options)
    {
        Name = name;
        LocalName = options.Extends ?? name;
        Factory = factory;
        ObservedAttributes = [.. options.ObservedAttributes];
        IsFormAssociated = options.IsFormAssociated;
        ForbidsShadowRoot = options.ForbidsShadowRoot;
        ForbidsInternals = options.ForbidsInternals;
    }
}
