using System.Collections.Generic;
using HyperText.Dom.CustomElements;

namespace HyperText.Dom;

// Reading and changing attributes. A name in the form of a string means the name in the markup, and
// HTML ignores its case. A name object and a value of HtmlAttribute mean exactly one attribute.
public partial class Element
{
    /// <summary>The value of the <c>id</c> attribute, or an empty string.</summary>
    public string Id
    {
        get => GetAttribute(HtmlAttribute.Id) ?? "";
        set => SetAttribute(HtmlAttribute.Id, value);
    }

    /// <summary>The value of the <c>class</c> attribute, or an empty string.</summary>
    public string ClassName
    {
        get => GetAttribute(HtmlAttribute.Class) ?? "";
        set => SetAttribute(HtmlAttribute.Class, value);
    }

    /// <summary>
    /// The value of the <c>slot</c> attribute, which means a place in a shadow tree, or an empty
    /// string.
    /// </summary>
    public string SlotName
    {
        get => GetAttribute(HtmlAttribute.Slot) ?? "";
        set => SetAttribute(HtmlAttribute.Slot, value);
    }

    /// <summary>A live view of the words in the <c>class</c> attribute.</summary>
    public TokenList ClassList => new(this, HtmlAttributeNames.Class);

    /// <summary>
    /// A live view of the words in the <c>part</c> attribute, which styles outside of a shadow tree
    /// can use.
    /// </summary>
    public TokenList PartList => new(this, HtmlAttributeNames.Part);

    /// <summary>A live view of the attributes whose name starts with <c>data-</c>.</summary>
    public DataSet DataSet => new(this);

    /// <summary>A live list of the attributes in the form of nodes.</summary>
    public AttributeMap AttributeNodes => new(this);

    /// <summary>Whether the element has any attribute.</summary>
    public bool HasAttributes => !Attributes.Entries.IsEmpty;

    // HTML documents ignore the case of the names of HTML elements and their attributes.
    private bool IgnoresCase => Name.Namespace is MarkupNamespace.Html && !Document.IsXml;

    /// <summary>Finds the value of an attribute that HTML defines.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <returns>The value, or null if the element lacks the attribute.</returns>
    public string? GetAttribute(HtmlAttribute attribute)
    {
        return Attributes.GetValue(attribute);
    }

    /// <summary>Finds the value of an attribute by its name.</summary>
    /// <param name="name">
    /// The name, as <see cref="Document.GetAttributeName(System.ReadOnlySpan{char})" /> returns it.
    /// </param>
    /// <returns>The value, or null if the element lacks the attribute.</returns>
    public string? GetAttribute(AttributeName name)
    {
        return Attributes.GetValue(name);
    }

    /// <summary>Finds the value of an attribute by its name in the markup.</summary>
    /// <param name="qualifiedName">The name with its prefix.</param>
    /// <returns>The value, or null if the element lacks the attribute.</returns>
    public string? GetAttribute(string qualifiedName)
    {
        return FindAttributeName(qualifiedName) is { } name
            ? Attributes.GetValue(name)
            : null;
    }

    /// <summary>Finds the value of an attribute in a namespace.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name. Upper and lower case are different.</param>
    /// <returns>The value, or null if the element lacks the attribute.</returns>
    public string? GetAttributeWithNamespace(string? namespaceUri, string localName)
    {
        return FindAttributeName(namespaceUri, localName) is { } name
            ? Attributes.GetValue(name)
            : null;
    }

    /// <summary>Checks whether the element has an attribute that HTML defines.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <returns>True if the attribute is there.</returns>
    public bool HasAttribute(HtmlAttribute attribute)
    {
        return GetAttribute(attribute) is not null;
    }

    /// <summary>Checks whether the element has an attribute.</summary>
    /// <param name="name">The name.</param>
    /// <returns>True if the attribute is there.</returns>
    public bool HasAttribute(AttributeName name)
    {
        return GetAttribute(name) is not null;
    }

    /// <summary>Checks whether the element has an attribute.</summary>
    /// <param name="qualifiedName">The name with its prefix, as it is in the markup.</param>
    /// <returns>True if the attribute is there.</returns>
    public bool HasAttribute(string qualifiedName)
    {
        return FindAttributeName(qualifiedName) is not null;
    }

    /// <summary>Checks whether the element has an attribute in a namespace.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name. Upper and lower case are different.</param>
    /// <returns>True if the attribute is there.</returns>
    public bool HasAttributeWithNamespace(string? namespaceUri, string localName)
    {
        return FindAttributeName(namespaceUri, localName) is not null;
    }

    /// <summary>Adds an attribute that HTML defines, or changes its value.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    /// <param name="value">The value.</param>
    public void SetAttribute(HtmlAttribute attribute, string value)
    {
        SetAttribute(HtmlAttributeNames.GetAttributeName(attribute), value);
    }

    /// <summary>Adds an attribute or changes its value.</summary>
    /// <param name="name">
    /// The name. If the attribute exists with another prefix, that one stays.
    /// </param>
    /// <param name="value">The value.</param>
    public void SetAttribute(AttributeName name, string value)
    {
        Document.RequireChangeable();
        var oldValue = GetAttribute(name);
        ChangeAttribute(name, oldValue, Attributes.SetValue(name, value));
    }

    /// <summary>Adds an attribute or changes its value.</summary>
    /// <param name="qualifiedName">The name as it is in the markup.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="DomException">The name is not valid.</exception>
    public void SetAttribute(string qualifiedName, string value)
    {
        SetAttribute(FindOrCreateAttributeName(qualifiedName), value);
    }

    /// <summary>Adds an attribute in a namespace or changes its value.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="qualifiedName">The name with its prefix, if it has one.</param>
    /// <param name="value">The value.</param>
    /// <exception cref="DomException">
    /// The name is not valid or does not fit the namespace.
    /// </exception>
    public void SetAttributeWithNamespace(string? namespaceUri, string qualifiedName, string value)
    {
        SetAttribute(Document.GetAttributeName(namespaceUri, qualifiedName), value);
    }

    /// <summary>Removes an attribute that HTML defines.</summary>
    /// <param name="attribute">Any value except <see cref="HtmlAttribute.Unknown" />.</param>
    public void RemoveAttribute(HtmlAttribute attribute)
    {
        RemoveAttribute(HtmlAttributeNames.GetAttributeName(attribute));
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="name">The name.</param>
    public void RemoveAttribute(AttributeName name)
    {
        Document.RequireChangeable();
        if (GetAttribute(name) is { } oldValue)
        {
            ChangeAttribute(name, oldValue, Attributes.Remove(name));
        }
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="qualifiedName">The name with its prefix, as it is in the markup.</param>
    public void RemoveAttribute(string qualifiedName)
    {
        if (FindAttributeName(qualifiedName) is { } name)
        {
            RemoveAttribute(name);
        }
    }

    /// <summary>Removes an attribute in a namespace.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name. Upper and lower case are different.</param>
    public void RemoveAttributeWithNamespace(string? namespaceUri, string localName)
    {
        if (FindAttributeName(namespaceUri, localName) is { } name)
        {
            RemoveAttribute(name);
        }
    }

    /// <summary>Adds an empty attribute, or removes it if it is there.</summary>
    /// <param name="qualifiedName">The name as it is in the markup.</param>
    /// <param name="isPresent">
    /// Whether the attribute is there at the end, or null for the opposite of now.
    /// </param>
    /// <returns>True if the attribute is there now.</returns>
    /// <exception cref="DomException">The name is not valid.</exception>
    public bool ToggleAttribute(string qualifiedName, bool? isPresent = null)
    {
        var name = FindOrCreateAttributeName(qualifiedName);
        var hasAttribute = HasAttribute(name);
        var needsAttribute = isPresent ?? !hasAttribute;
        if (needsAttribute && !hasAttribute)
        {
            SetAttribute(name, "");
        }

        if (!needsAttribute && hasAttribute)
        {
            RemoveAttribute(name);
        }

        return needsAttribute;
    }

    /// <summary>Returns an attribute in the form of a node.</summary>
    /// <param name="qualifiedName">The name with its prefix, as it is in the markup.</param>
    /// <returns>
    /// The node, which is the same for each call, or null if the element lacks the attribute.
    /// </returns>
    public AttributeNode? GetAttributeNode(string qualifiedName)
    {
        return FindAttributeName(qualifiedName) is { } name
            ? GetAttributeNode(name)
            : null;
    }

    /// <summary>Returns an attribute in the form of a node.</summary>
    /// <param name="name">The name.</param>
    /// <returns>
    /// The node, which is the same for each call, or null if the element lacks the attribute.
    /// </returns>
    public AttributeNode? GetAttributeNode(AttributeName name)
    {
        if (FindAttributeNode(name) is { } existing)
        {
            return existing;
        }

        if (GetAttribute(name) is not { } value)
        {
            return null;
        }

        // The name of the entry has the right prefix.
        var index = Attributes.FindIndex(name);
        var node = new AttributeNode(Document, Attributes.Entries[index].Name, value);
        AttachAttributeNode(node);
        return node;
    }

    /// <summary>Returns an attribute in a namespace in the form of a node.</summary>
    /// <param name="namespaceUri">The URI of the namespace, or null.</param>
    /// <param name="localName">The unprefixed name. Upper and lower case are different.</param>
    /// <returns>
    /// The node, which is the same for each call, or null if the element lacks the attribute.
    /// </returns>
    public AttributeNode? GetAttributeNodeWithNamespace(string? namespaceUri, string localName)
    {
        return FindAttributeName(namespaceUri, localName) is { } name
            ? GetAttributeNode(name)
            : null;
    }

    /// <summary>
    /// Adds an attribute, in place of the one with the same name if there is one.
    /// </summary>
    /// <param name="attribute">The attribute, which must not belong to another element.</param>
    /// <returns>The former attribute, or null.</returns>
    /// <exception cref="DomException">The attribute belongs to another element.</exception>
    public AttributeNode? SetAttributeNode(AttributeNode attribute)
    {
        Document.RequireChangeable();
        if (attribute.OwnerElement == this)
        {
            return attribute;
        }

        if (attribute.OwnerElement is not null)
        {
            throw new DomException(DomErrorKind.AttributeInUse, "The attribute belongs to another element.");
        }

        var formerNode = GetAttributeNode(attribute.Name);
        var oldValue = GetAttribute(attribute.Name);
        if (formerNode is not null)
        {
            DetachAttributeNode(formerNode, oldValue!);
        }

        var value = attribute.Value;
        AttachAttributeNode(attribute);
        ChangeAttribute(attribute.Name, oldValue, Attributes.Replace(attribute.Name, value));
        return formerNode;
    }

    /// <summary>Removes an attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The same attribute, which does not belong to an element anymore.</returns>
    /// <exception cref="DomException">The attribute does not belong to this element.</exception>
    public AttributeNode RemoveAttributeNode(AttributeNode attribute)
    {
        if (attribute.OwnerElement != this)
        {
            throw new DomException(DomErrorKind.NotFound, "The attribute does not belong to this element.");
        }

        RemoveAttribute(attribute.Name);
        return attribute;
    }

    // Reverses a change of a single attribute, so that the element has exactly the same attributes
    // as before in the same order.
    internal void RestoreAttributes(AttributeSet attributes)
    {
        Document.RequireChangeable();
        var name = FindDifference(Attributes, attributes) ?? FindDifference(attributes, Attributes);
        if (name is not null)
        {
            ChangeAttribute(name, GetAttribute(name), attributes);
        }
    }

    private static AttributeName? FindDifference(AttributeSet first, AttributeSet second)
    {
        foreach (var entry in first.Entries)
        {
            if (second.GetValue(entry.Name) != entry.Value)
            {
                return entry.Name;
            }
        }

        return null;
    }

    // Lets the tests check that a search does not create nodes for attributes.
    internal bool HasAttributeNodes => _extras?.AttributeNodes is { Count: > 0 };

    internal void MoveAttributeNodes(Document document)
    {
        if (_extras?.AttributeNodes is not { } nodes)
        {
            return;
        }

        foreach (var node in nodes)
        {
            node.Document = document;
        }
    }

    // For elements whose state depends on an attribute. The method can change other attributes,
    // because the observers know this change already.
    private protected virtual void UpdateAfterAttributeChange(AttributeName name, string? oldValue)
    {
        if (name.Attribute is HtmlAttribute.Nonce && _extras is not null)
        {
            _extras.Nonce = null;
        }
    }

    // Every change of an attribute goes through this method, except for those of the parser.
    private void ChangeAttribute(AttributeName name, string? oldValue, AttributeSet attributes)
    {
        using var operation = ChangeOperation.Begin();
        var previous = Attributes;
        if (name.Attribute is HtmlAttribute.Is && _extras is not { HasOwnIsValue: true })
        {
            // The element was created with the old value, and that one stays.
            IsValue = oldValue;
        }

        Document.PrepareSlotAttribute(this, name);
        Attributes = attributes;
        if (oldValue is not null && FindAttributeNode(name) is { } node && attributes.GetValue(name) is null)
        {
            DetachAttributeNode(node, oldValue);
        }

        _extras?.References?.Remove(name.Attribute);

        // The new value decides about the form from now on.
        if (name.Attribute is HtmlAttribute.Form)
        {
            EndParserForm();
        }

        Document.CompleteAttributeChange(this, previous);
        if (Document.HasMutationObservers)
        {
            RegisteredObserver.RecordAttributeChange(this, name, oldValue);
        }

        EnqueueAttributeReaction(name, oldValue);
        UpdateAfterAttributeChange(name, oldValue);
        if (name.Attribute is HtmlAttribute.Id or HtmlAttribute.Form or HtmlAttribute.Disabled)
        {
            Document.ReportFormStates();
        }
    }

    private AttributeName? FindAttributeName(string qualifiedName)
    {
        var name = IgnoresCase
            ? AsciiLetters.ToLower(qualifiedName)
            : qualifiedName;
        return Attributes.FindName(name);
    }

    private AttributeName? FindAttributeName(string? namespaceUri, string localName)
    {
        var uri = namespaceUri is ""
            ? null
            : namespaceUri;
        foreach (var attribute in Attributes.Entries)
        {
            if (attribute.Name.LocalName == localName && attribute.Name.NamespaceUri == uri)
            {
                return attribute.Name;
            }
        }

        return null;
    }

    private AttributeName FindOrCreateAttributeName(string qualifiedName)
    {
        if (!NameRules.IsAttributeLocalName(qualifiedName))
        {
            throw new DomException(DomErrorKind.InvalidCharacter, $"The name '{qualifiedName}' is not valid.");
        }

        var name = IgnoresCase
            ? AsciiLetters.ToLower(qualifiedName)
            : qualifiedName;
        return Attributes.FindName(name) ?? Document.GetAttributeName(name);
    }

    private AttributeNode? FindAttributeNode(AttributeName name)
    {
        return _extras?.AttributeNodes?.Find(node => node.Name.Equals(name));
    }

    private void AttachAttributeNode(AttributeNode node)
    {
        _extras ??= new ElementExtras();
        _extras.AttributeNodes ??= new List<AttributeNode>();
        _extras.AttributeNodes.Add(node);
        node.Attach(this);
    }

    private void DetachAttributeNode(AttributeNode node, string value)
    {
        _extras!.AttributeNodes!.Remove(node);
        node.Detach(value);
    }
}
