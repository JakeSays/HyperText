using System;
using System.Collections.Generic;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Dom;

// The custom elements of a document. While it does not use a registry, none of this costs any time.
public sealed partial class Document
{
    // The registries that know about this document, so that their new definitions also count for
    // its elements.
    private HashSet<CustomElementRegistry>? _registries;

    /// <summary>
    /// The definitions of custom elements, or null. Setting a registry adds the behaviors to the
    /// elements that are already there.
    /// </summary>
    public CustomElementRegistry? CustomElementRegistry
    {
        get;
        set
        {
            field = value;
            if (value is null)
            {
                return;
            }

            UseRegistry(value);
            using var operation = ChangeOperation.Begin();
            UpgradeSubtree(this);
        }
    }

    // Whether any node has a registry. Stays true after the last one is gone.
    internal bool UsesRegistries { get; private set; }

    // The custom elements that are form fields. They have to learn when their form changes.
    internal WeakList<HtmlElement> CustomFields { get; } = new();

    /// <summary>Creates an element that is not in the tree yet.</summary>
    /// <param name="localName">The name of the tag. An HTML document ignores its case.</param>
    /// <param name="options">What decides about the custom definition of the element.</param>
    /// <returns>An element that lacks attributes and children.</returns>
    /// <exception cref="DomException">The name is not valid.</exception>
    public Element CreateElement(string localName, ElementCreationOptions options)
    {
        return CreateElement(GetElementNameForCode(localName), options);
    }

    /// <summary>Creates an element in any namespace that is not in the tree yet.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <param name="options">What decides about the custom definition of the element.</param>
    /// <returns>An element that lacks attributes and children.</returns>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public Element CreateElementWithNamespace(string? namespaceUri, string qualifiedName, ElementCreationOptions options)
    {
        return CreateElement(GetElementName(namespaceUri, qualifiedName), options);
    }

    /// <summary>
    /// Copies a node from any document. The copy belongs to this one, but is not inside of its
    /// tree.
    /// </summary>
    /// <param name="node">The node, which stays as it is.</param>
    /// <param name="options">What to copy, and the registry for copies from a template.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="DomException">The node is a document or a shadow root.</exception>
    public Node ImportNode(Node node, ImportNodeOptions options)
    {
        if (node.Kind is NodeKind.Document || node is ShadowRoot)
        {
            throw new DomException(DomErrorKind.NotSupported, "A document or a shadow root cannot be imported.");
        }

        var registry = default(RegistryAssignment);
        if (options.CustomElementRegistry is not null)
        {
            UseRegistry(options.CustomElementRegistry);
            registry = RegistryAssignment.CreateOwn(options.CustomElementRegistry);
        }

        using var operation = ChangeOperation.Begin();
        return node.CloneInto(this, !options.ExcludesDescendants, registry);
    }

    // Connects a registry with this document. Null means that code said that a node does not have
    // one.
    internal void UseRegistry(CustomElementRegistry? registry)
    {
        UsesRegistries = true;
        if (registry is null)
        {
            return;
        }

        _registries ??= [];
        if (_registries.Add(registry))
        {
            registry.AddDocument(this);
        }
    }

    // For a new definition. The elements get their behaviors at the end of the operation of the
    // caller.
    internal void UpgradeElements(CustomElementRegistry registry, CustomElementDefinition definition)
    {
        foreach (var node in new NodesWithShadows(this))
        {
            if (node is Element { CanBeCustom: true } element
                && element.Name.LocalName == definition.LocalName
                && (definition.Name == definition.LocalName || element.IsValue == definition.Name)
                && element.CustomElementRegistry == registry)
            {
                element.EnqueueUpgrade();
            }
        }
    }

    internal void UpgradeSubtree(Node root)
    {
        if (!UsesRegistries)
        {
            return;
        }

        foreach (var node in new NodesWithShadows(root))
        {
            (node as Element)?.EnqueueUpgrade();
        }
    }

    // After a change anywhere in the tree, a field can belong to another form. Pages have only a
    // few such fields.
    internal void ReportFormStates()
    {
        if (CustomFields.IsEmpty)
        {
            return;
        }

        foreach (var field in CustomFields.GetItems())
        {
            if (field.IsCustom)
            {
                field.ReportFormState();
            }
        }
    }

    private Element CreateElement(ElementName name, ElementCreationOptions options)
    {
        var element = CreateElement(name, AttributeSet.Empty);
        if (options.HasOwnRegistry)
        {
            element.Registry = RegistryAssignment.CreateOwn(options.CustomElementRegistry);
        }

        // The definition of the tag itself wins, and the element then does not extend another one.
        if (options.Is is not null && element.CustomElementRegistry?.FindDefinition(name.LocalName, options.Is)?.Name != name.LocalName)
        {
            element.IsValue = options.Is;
        }

        return UsesRegistries
            ? element.CustomizeAtOnce()
            : element;
    }

    // For a node that gets into the contents of a template, or out of them.
    private void MoveAcrossTemplate(ContainerNode root, bool belongsToTemplate)
    {
        foreach (var node in new NodesWithShadows(root))
        {
            if (node is not ContainerNode container)
            {
                continue;
            }

            var registry = UsesRegistries
                ? ChooseNextRegistry(node)
                : default;
            container.BelongsToTemplate = belongsToTemplate;
            if (UsesRegistries)
            {
                AssignRegistry(node, registry);
            }
        }
    }

    private static RegistryAssignment ChooseNextRegistry(Node node)
    {
        return node switch
        {
            Element element => element.ChooseNextRegistry(),
            ShadowRoot shadowRoot => shadowRoot.ChooseNextRegistry(),
            _ => default,
        };
    }

    private static void AssignRegistry(Node node, RegistryAssignment registry)
    {
        switch (node)
        {
            case Element element:
                element.Registry = registry;
                break;
            case ShadowRoot shadowRoot:
                shadowRoot.Registry = registry;
                break;
        }
    }

    private void UpdateCustomElementsAfterInsertion(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (!UsesRegistries)
        {
            return;
        }

        ReportFormStates();
        if (!parent.IsConnected)
        {
            return;
        }

        foreach (var root in nodes)
        {
            foreach (var node in new NodesWithShadows(root))
            {
                if (node is not Element element)
                {
                    continue;
                }

                if (!element.IsCustom)
                {
                    element.EnqueueUpgrade();
                }
                else if (_isMoving)
                {
                    element.EnqueueReaction(behavior => behavior.OnMoved());
                }
                else
                {
                    element.EnqueueReaction(behavior => behavior.OnConnected());
                }
            }
        }
    }

    private void UpdateCustomElementsAfterRemoval(ContainerNode parent, ReadOnlySpan<Node> nodes)
    {
        if (!UsesRegistries || _isMoving)
        {
            return;
        }

        if (parent.IsConnected)
        {
            foreach (var root in nodes)
            {
                foreach (var node in new NodesWithShadows(root))
                {
                    if (node is Element { IsCustom: true } element)
                    {
                        element.EnqueueReaction(behavior => behavior.OnDisconnected());
                    }
                }
            }
        }

        ReportFormStates();
    }

    // The node belongs to this document already.
    private void UpdateCustomElementAfterAdoption(Node node, Document oldDocument)
    {
        if (node is not Element element)
        {
            return;
        }

        if (element is HtmlElement { IsCustomField: true } field)
        {
            oldDocument.CustomFields.Remove(field);
            CustomFields.Add(field);
        }

        if (element.IsCustom)
        {
            element.EnqueueReaction(behavior => behavior.OnAdopted(oldDocument));
        }
    }
}
