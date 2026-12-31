using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom.Elements;

namespace HyperText.Dom.CustomElements;

/// <summary>
/// Connects tags such as <c>my-button</c> with classes that add a behavior to the elements.
/// </summary>
/// <remarks>
/// <para>
/// Set <see cref="Document.CustomElementRegistry" /> to use a registry. Several documents can share
/// one, and a shadow tree or a single element can have its own.
/// </para>
/// <para>
/// Documents on different threads can use the same registry, but <see cref="Define" /> changes all
/// of them. Call it before the other threads start, or on the thread that uses the documents.
/// </para>
/// </remarks>
public sealed class CustomElementRegistry
{
    private readonly Dictionary<string, CustomElementDefinition> _definitions = [];
    private readonly Dictionary<string, TaskCompletionSource<Func<HtmlElement, CustomElement>>> _waiting = [];
    private readonly WeakList<Document> _documents = new();
    private readonly Lock _lock = new();

    /// <summary>Creates an empty registry.</summary>
    public CustomElementRegistry()
    {
    }

    /// <summary>
    /// Defines a name. Elements that already exist with this name get their behavior at once.
    /// </summary>
    /// <param name="name">
    /// The name, which starts with a lowercase letter, contains a hyphen and does not contain
    /// uppercase letters.
    /// </param>
    /// <param name="factory">Creates the behavior for an element.</param>
    /// <param name="options">The other properties, or null for the default ones.</param>
    /// <exception cref="DomException">
    /// The name is not valid, the name or the factory is already in use, or the extended tag does
    /// not exist.
    /// </exception>
    public void Define(string name, Func<HtmlElement, CustomElement> factory, ElementDefinitionOptions? options = null)
    {
        if (!CustomElementName.IsValid(name))
        {
            throw CreateNameException(name);
        }

        var definition = new CustomElementDefinition(name, factory, options ?? new ElementDefinitionOptions());
        RequireExtensible(options?.Extends);
        TaskCompletionSource<Func<HtmlElement, CustomElement>>? waiting;
        List<Document> documents;
        lock (_lock)
        {
            if (_definitions.ContainsKey(name))
            {
                throw new DomException(DomErrorKind.NotSupported, $"The name '{name}' has a definition already.");
            }

            if (FindName(factory) is { } otherName)
            {
                throw new DomException(DomErrorKind.NotSupported, $"The factory already belongs to the name '{otherName}'.");
            }

            _definitions.Add(name, definition);
            _waiting.Remove(name, out waiting);
            documents = _documents.GetItems();
        }

        using (ChangeOperation.Begin())
        {
            foreach (var document in documents)
            {
                document.UpgradeElements(this, definition);
            }
        }

        waiting?.SetResult(factory);
    }

    /// <summary>
    /// Finds what creates the behavior for a name. Browsers call this method "get".
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The factory, or null if the name does not have a definition.</returns>
    public Func<HtmlElement, CustomElement>? GetFactory(string name)
    {
        lock (_lock)
        {
            return _definitions.GetValueOrDefault(name)?.Factory;
        }
    }

    /// <summary>Finds the name that a factory belongs to.</summary>
    /// <param name="factory">The factory.</param>
    /// <returns>The name, or null if the factory does not belong to a definition.</returns>
    public string? GetName(Func<HtmlElement, CustomElement> factory)
    {
        lock (_lock)
        {
            return FindName(factory);
        }
    }

    /// <summary>Waits until a name has a definition.</summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The factory. If the name is not valid, the task fails with a <see cref="DomException" />.
    /// </returns>
    public Task<Func<HtmlElement, CustomElement>> WhenDefined(string name)
    {
        if (!CustomElementName.IsValid(name))
        {
            return Task.FromException<Func<HtmlElement, CustomElement>>(CreateNameException(name));
        }

        lock (_lock)
        {
            if (_definitions.TryGetValue(name, out var definition))
            {
                return Task.FromResult(definition.Factory);
            }

            if (!_waiting.TryGetValue(name, out var waiting))
            {
                waiting = new TaskCompletionSource<Func<HtmlElement, CustomElement>>(TaskCreationOptions.RunContinuationsAsynchronously);
                _waiting.Add(name, waiting);
            }

            return waiting.Task;
        }
    }

    /// <summary>
    /// Adds the behaviors to a subtree outside of a document. Usually this happens when the
    /// elements become a part of one.
    /// </summary>
    /// <param name="root">
    /// The node that contains the elements. Those that use another registry stay as they are.
    /// </param>
    public void Upgrade(Node root)
    {
        using var operation = ChangeOperation.Begin();
        foreach (var node in new NodesWithShadows(root))
        {
            if (node is Element element && element.CustomElementRegistry == this)
            {
                element.EnqueueUpgrade();
            }
        }
    }

    /// <summary>Assigns this registry to everything in a subtree that does not have one.</summary>
    /// <param name="root">
    /// The node. If it is a document or a shadow root, new elements inside of it use the registry
    /// too.
    /// </param>
    public void Initialize(Node root)
    {
        using var operation = ChangeOperation.Begin();
        switch (root)
        {
            case Document { CustomElementRegistry: null } document:
                document.CustomElementRegistry = this;
                break;
            case ShadowRoot { CustomElementRegistry: null } shadowRoot:
                shadowRoot.Registry = RegistryAssignment.CreateOwn(this);
                break;
        }

        for (var node = root; node is not null; node = node.GetNext(root))
        {
            if (node is not Element element)
            {
                continue;
            }

            if (element.CustomElementRegistry is null)
            {
                element.Registry = RegistryAssignment.CreateOwn(this);
            }

            if (element.CustomElementRegistry == this)
            {
                element.EnqueueUpgrade();
            }
        }
    }

    // The registry only keeps weak references to its documents.
    internal void AddDocument(Document document)
    {
        lock (_lock)
        {
            _documents.Add(document);
        }
    }

    // The name in the "is" attribute can be null.
    internal CustomElementDefinition? FindDefinition(string localName, string? isValue)
    {
        lock (_lock)
        {
            if (_definitions.TryGetValue(localName, out var definition) && definition.LocalName == localName)
            {
                return definition;
            }

            return isValue is not null && _definitions.TryGetValue(isValue, out var extension) && extension.LocalName == localName
                ? extension
                : null;
        }
    }

    private static DomException CreateNameException(string name)
    {
        return new DomException(DomErrorKind.Syntax, $"'{name}' is not a valid name for a custom element.");
    }

    // Custom elements and tags that HTML does not define cannot be extended.
    private static void RequireExtensible(string? tag)
    {
        if (tag is null)
        {
            return;
        }

        var name = ElementName.FindKnown(MarkupNamespace.Html, tag);
        if (name is null || new Document().CreateElement(name) is UnknownElement)
        {
            throw new DomException(DomErrorKind.NotSupported, $"The tag '{tag}' cannot be extended.");
        }
    }

    private string? FindName(Func<HtmlElement, CustomElement> factory)
    {
        foreach (var definition in _definitions.Values)
        {
            if (definition.Factory == factory)
            {
                return definition.Name;
            }
        }

        return null;
    }
}
