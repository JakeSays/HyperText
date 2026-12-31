using System;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// How an element becomes a custom one, and which registry it uses.
public partial class Element
{
    /// <summary>
    /// What a program added to this element with a <see cref="CustomElementRegistry" />, or null.
    /// </summary>
    public CustomElement? CustomElement => _extras?.Custom?.Behavior;

    /// <summary>
    /// The registry that this element uses, or null. An element keeps the registry that it got at
    /// first when it moves inside of its document. In the contents of a template, elements do not
    /// have one.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry => Registry.FindRegistry(this);

    internal RegistryAssignment Registry
    {
        get => _extras?.Registry ?? default;
        set
        {
            if (value.Source is RegistrySource.Document)
            {
                // The default value does not need any memory.
                _extras?.Registry = default;
                return;
            }

            CreateExtras().Registry = value;
            Document.UseRegistry(value.Registry);
        }
    }

    internal override RegistryAssignment ChildRegistry => Registry;

    // The definition that the element extends its tag with. The "is" attribute only counts at the
    // beginning.
    internal string? IsValue
    {
        get => _extras is { HasOwnIsValue: true }
            ? _extras.IsValue
            : GetAttribute(HtmlAttribute.Is);
        set
        {
            var extras = CreateExtras();
            extras.HasOwnIsValue = true;
            extras.IsValue = value;
        }
    }

    // Null if the attribute itself counts.
    internal string? OwnIsValue => _extras is { HasOwnIsValue: true }
        ? _extras.IsValue
        : null;

    // Whether a registry can have a definition for the element.
    internal bool CanBeCustom => this is HtmlElement && ((Tag is HtmlTag.Unknown && this is not UnknownElement) || IsValue is not null);

    internal bool IsCustom => _extras?.Custom is { State: CustomElementState.Custom };

    // The states that the element defined for itself, for selectors such as ":state(loading)".
    internal CustomStateSet? CustomStates => _extras?.Custom?.Internals?.States;

    // The factory of the definition can use the element already.
    private protected bool IsCustomOrPrecustomized => _extras?.Custom is { State: CustomElementState.Custom or CustomElementState.Precustomized };

    // What counts after the element gets another document, or gets into a template or out of it.
    // The parent, if there is one, has its new registry already. An element that lacks a registry
    // stays that way if the parent does not use the one of the document.
    internal RegistryAssignment ChooseNextRegistry()
    {
        if (CustomElementRegistry is not null)
        {
            return Registry.Source is RegistrySource.Document || Registry.BelongsTo(Document)
                ? default
                : Registry;
        }

        var parentRegistry = Parent switch
        {
            Element parent => parent.Registry,
            ShadowRoot parent => parent.Registry,
            _ => default,
        };
        return parentRegistry.Source is RegistrySource.Document
            ? default
            : RegistryAssignment.Missing;
    }

    internal CustomElementData CreateCustomData()
    {
        return CreateExtras().Custom ??= new CustomElementData();
    }

    // Calls a method of the behavior at the end of the current operation.
    internal void EnqueueReaction(Action<CustomElement> reaction)
    {
        var behavior = _extras!.Custom!.Behavior!;
        CustomElementReactions.Current.Enqueue(this, () => reaction(behavior));
    }

    // At the end of the current operation, the element gets its behavior if there is a definition
    // for it.
    internal void EnqueueUpgrade()
    {
        var state = _extras?.Custom?.State ?? CustomElementState.Undefined;
        if (state is CustomElementState.Undefined && CanBeCustom && FindDefinition() is { } definition)
        {
            CustomElementReactions.Current.Enqueue(this, () => Upgrade(definition));
        }
    }

    // For an element that code creates. It gets its behavior before the caller sees it. After an
    // error, the caller gets an empty element that lacks a behavior, and everything that the
    // factory added is gone.
    internal Element CustomizeAtOnce()
    {
        if (!CanBeCustom || FindDefinition() is not { } definition)
        {
            return this;
        }

        var result = this;
        CustomElementReactions.Current.RunSeparately(() =>
        {
            try
            {
                Upgrade(definition);
                RequireNew(definition);
            }
            catch (Exception exception)
            {
                Document.Microtasks.ReportError(exception);
                result = definition.Name == Name.LocalName
                    ? CreateFailed()
                    : this;
            }

            CustomElementReactions.Run(this);
        });
        return result;
    }

    private CustomElementDefinition? FindDefinition()
    {
        return CustomElementRegistry?.FindDefinition(Name.LocalName, IsValue);
    }

    private void Upgrade(CustomElementDefinition definition)
    {
        var custom = CreateCustomData();
        if (custom.State is not CustomElementState.Undefined)
        {
            return;
        }

        // These calls come after the factory, but they describe the element as it was before.
        foreach (var attribute in Attributes.Entries)
        {
            if (definition.ObservedAttributes.Contains(attribute.Name.LocalName))
            {
                custom.Reactions.Enqueue(() => custom.Behavior!.OnAttributeChanged(attribute.Name, null, attribute.Value));
            }
        }

        if (IsConnected)
        {
            custom.Reactions.Enqueue(() => custom.Behavior!.OnConnected());
        }

        custom.Definition = definition;
        try
        {
            custom.Behavior = CreateBehavior(definition, custom);
        }
        catch
        {
            ForgetBehavior();
            throw;
        }

        custom.State = CustomElementState.Custom;
        if (definition.IsFormAssociated)
        {
            var field = (HtmlElement)this;
            Document.CustomFields.Add(field);
            field.ReportFormState();
        }
    }

    private CustomElement CreateBehavior(CustomElementDefinition definition, CustomElementData custom)
    {
        if (definition.ForbidsShadowRoot && ShadowRoot is not null)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The element {this} must not have a shadow root.");
        }

        custom.State = CustomElementState.Precustomized;
        var behavior = definition.Factory((HtmlElement)this);
        return behavior.Element == this
            ? behavior
            : throw new InvalidOperationException($"The factory for '{definition.Name}' returned the object of another element.");
    }

    // The caller of CreateElement expects an empty element. The class that extends a tag can add
    // something to it.
    private void RequireNew(CustomElementDefinition definition)
    {
        if (definition.Name == Name.LocalName && (HasAttributes || FirstChild is not null || Parent is not null))
        {
            throw new DomException(DomErrorKind.NotSupported, $"The factory for '{definition.Name}' must not add attributes or children, and must not insert the element.");
        }
    }

    private void ForgetBehavior()
    {
        var custom = CreateCustomData();
        custom.State = CustomElementState.Failed;
        custom.Definition = null;
        custom.Behavior = null;
        custom.Internals = null;
        custom.Reactions.Clear();
        if (this is HtmlElement field)
        {
            Document.CustomFields.Remove(field);
        }
    }

    private Element CreateFailed()
    {
        var element = Document.CreateElement(Name, AttributeSet.Empty);
        element.Registry = Registry;
        element.CreateCustomData().State = CustomElementState.Failed;
        return element;
    }

    private void EnqueueAttributeReaction(AttributeName name, string? oldValue)
    {
        if (_extras?.Custom is { State: CustomElementState.Custom, Definition: { } definition } && definition.ObservedAttributes.Contains(name.LocalName))
        {
            var newValue = GetAttribute(name);
            EnqueueReaction(behavior => behavior.OnAttributeChanged(name, oldValue, newValue));
        }
    }
}
