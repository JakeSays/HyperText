// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;

namespace HyperText.Parsing;

/// <summary>Removes unwanted elements, attributes and other parts while markup is parsed.</summary>
/// <remarks>
/// <para>
/// This is the sanitizer of the HTML Standard. Use it through <see cref="HtmlParserOptions" />. The
/// methods that change the rules return false if the rules already had that effect.
/// </para>
/// <para>
/// A sanitizer removes exactly what its rules exclude. For markup from a source that is not
/// trusted, call <see cref="RemoveUnsafe" /> after the last change, or use the default rules, which
/// are safe.
/// </para>
/// </remarks>
public sealed partial class HtmlSanitizer
{
    private const string DataAttributePrefix = "data-";

    // Of each of the next three pairs, one is null.
    private readonly HashSet<ElementName>? _allowedElements;
    private readonly HashSet<ElementName>? _removedElements;

    private readonly HashSet<AttributeName>? _allowedAttributes;
    private readonly HashSet<AttributeName>? _removedAttributes;

    private readonly HashSet<string>? _allowedInstructions;
    private readonly HashSet<string>? _removedInstructions;

    private readonly HashSet<ElementName> _replacedElements;

    // Only allowed elements can have an entry here.
    private readonly Dictionary<ElementName, HashSet<AttributeName>> _allowedAttributesPerElement = [];
    private readonly Dictionary<ElementName, HashSet<AttributeName>> _removedAttributesPerElement = [];

    private bool _keepsComments;
    private bool _keepsJavaScriptUris;

    // Null if there is a list of removed attributes, because every other attribute stays then.
    private bool? _keepsDataAttributes;

    // Follows the rules of the standard for lists that contradict each other.
    private bool IsValid
    {
        get
        {
            var hasBothLists = (_allowedElements is not null && _removedElements is not null)
                || (_allowedAttributes is not null && _removedAttributes is not null)
                || (_allowedInstructions is not null && _removedInstructions is not null);
            if (hasBothLists || _replacedElements.Overlaps(SanitizerPresets.IrreplaceableElements))
            {
                return false;
            }

            if (_replacedElements.Overlaps(_allowedElements ?? []) || _replacedElements.Overlaps(_removedElements ?? []))
            {
                return false;
            }

            return _allowedAttributes is not null
                ? AreAllowedAttributesValid(_allowedAttributes)
                : _keepsDataAttributes is null && AreRemovedAttributesValid(_removedAttributes!);
        }
    }

    /// <summary>
    /// Creates a sanitizer with the default rules of the standard. They keep text with its
    /// structure and links, and remove scripts, styles, images, forms, comments and everything that
    /// can load another page.
    /// </summary>
    public HtmlSanitizer()
        : this(SanitizerPresets.Default, false)
    {
    }

    private HtmlSanitizer(HtmlSanitizerConfiguration configuration, bool keepsUnspecified)
    {
        _removedElements = CreateSet(configuration.RemovedElements);
        if (configuration.AllowedElements is not null)
        {
            _allowedElements = [];
            AddAllowedElements(configuration.AllowedElements, _allowedElements);
        }
        else
        {
            _removedElements ??= [];
        }

        _replacedElements = CreateSet(configuration.ReplacedElements) ?? [];
        _allowedAttributes = CreateSet(configuration.AllowedAttributes);
        _removedAttributes = CreateSet(configuration.RemovedAttributes);
        if (_allowedAttributes is null)
        {
            _removedAttributes ??= [];
        }

        _allowedInstructions = CreateSet(configuration.AllowedInstructions);
        _removedInstructions = CreateSet(configuration.RemovedInstructions);
        if (_allowedInstructions is null && _removedInstructions is null)
        {
            _allowedInstructions = keepsUnspecified
                ? null
                : [];
            _removedInstructions = keepsUnspecified
                ? []
                : null;
        }

        _keepsComments = configuration.KeepsComments ?? keepsUnspecified;
        _keepsJavaScriptUris = configuration.KeepsJavaScriptUris ?? keepsUnspecified;
        _keepsDataAttributes = _allowedAttributes is null
            ? configuration.KeepsDataAttributes
            : configuration.KeepsDataAttributes ?? keepsUnspecified;
    }

    /// <summary>Creates a sanitizer with other rules.</summary>
    /// <param name="configuration">The rules.</param>
    /// <param name="keepsUnspecified">
    /// Whether comments, <c>data-</c> attributes, processing instructions and <c>javascript:</c>
    /// URIs stay if the configuration does not specify them. Elements and attributes always stay
    /// then.
    /// </param>
    /// <returns>
    /// The sanitizer, or null if the configuration contradicts itself, for example because the same
    /// element is allowed and removed.
    /// </returns>
    public static HtmlSanitizer? Create(HtmlSanitizerConfiguration configuration, bool keepsUnspecified)
    {
        if (configuration.HasDuplicates)
        {
            return null;
        }

        var sanitizer = new HtmlSanitizer(configuration, keepsUnspecified);
        return sanitizer.IsValid
            ? sanitizer
            : null;
    }

    /// <summary>Lists the current rules.</summary>
    /// <returns>
    /// A configuration in which everything is specified, with all lists in alphabetical order.
    /// </returns>
    public HtmlSanitizerConfiguration GetConfiguration()
    {
        return new HtmlSanitizerConfiguration(
            Sort(_allowedElements)?.ConvertAll(CreateElementRule),
            Sort(_removedElements),
            Sort(_replacedElements),
            Sort(_allowedAttributes),
            Sort(_removedAttributes),
            Sort(_allowedInstructions),
            Sort(_removedInstructions),
            _keepsComments,
            _keepsDataAttributes,
            _keepsJavaScriptUris);
    }

    /// <summary>Creates a sanitizer with the same rules.</summary>
    /// <returns>The copy, which can change independently.</returns>
    public HtmlSanitizer Clone()
    {
        return new HtmlSanitizer(GetConfiguration(), false);
    }

    /// <summary>Keeps an element, with the general rules for its attributes.</summary>
    /// <param name="name">The name of the element.</param>
    /// <returns>True if the rules changed.</returns>
    public bool AllowElement(ElementName name)
    {
        var element = new SanitizerElement(name);
        return AllowElement(element);
    }

    /// <summary>Keeps an element, with rules of its own for its attributes.</summary>
    /// <param name="element">The element and its attributes.</param>
    /// <returns>
    /// True if the rules changed. The result is always false if the sanitizer has a list of removed
    /// elements and the element has attribute rules, because only a list of allowed elements can
    /// store them.
    /// </returns>
    public bool AllowElement(SanitizerElement element)
    {
        var allowedAttributes = CreateSet(element.AllowedAttributes);
        var removedAttributes = CreateSet(element.RemovedAttributes);
        if (_allowedElements is null)
        {
            if (allowedAttributes is not null || removedAttributes is { Count: > 0 })
            {
                return false;
            }

            var wasReplacedBefore = _replacedElements.Remove(element.Name);
            var wasRemoved = _removedElements!.Remove(element.Name);
            return wasReplacedBefore || wasRemoved;
        }

        var wasReplaced = _replacedElements.Remove(element.Name);
        if (_allowedAttributes is null)
        {
            if (allowedAttributes is not null && removedAttributes is not null)
            {
                allowedAttributes.ExceptWith(removedAttributes);
                removedAttributes = null;
            }

            allowedAttributes?.ExceptWith(_removedAttributes!);
            removedAttributes?.ExceptWith(_removedAttributes!);
        }
        else
        {
            allowedAttributes?.ExceptWith(_allowedAttributes);
            removedAttributes?.IntersectWith(_allowedAttributes);
            if (_keepsDataAttributes is true)
            {
                allowedAttributes?.RemoveWhere(IsDataAttribute);
            }
        }

        var isNew = _allowedElements.Add(element.Name);
        var hasOtherAllowedAttributes = Store(_allowedAttributesPerElement, element.Name, allowedAttributes);
        var hasOtherRemovedAttributes = Store(_removedAttributesPerElement, element.Name, removedAttributes);
        return wasReplaced || isNew || hasOtherAllowedAttributes || hasOtherRemovedAttributes;
    }

    /// <summary>Removes an element together with its content.</summary>
    /// <param name="name">The name of the element.</param>
    /// <returns>True if the rules changed.</returns>
    public bool RemoveElement(ElementName name)
    {
        var wasReplaced = _replacedElements.Remove(name);
        var isChanged = _allowedElements is null
            ? _removedElements!.Add(name)
            : RemoveAllowedElement(name);
        return wasReplaced || isChanged;
    }

    /// <summary>Removes an element while its content stays.</summary>
    /// <param name="name">
    /// The name of the element. The rules do not change for <c>html</c>, <c>svg</c> and
    /// <c>math</c>, because their content makes sense only inside of them.
    /// </param>
    /// <returns>True if the rules changed.</returns>
    public bool ReplaceElement(ElementName name)
    {
        if (SanitizerPresets.IrreplaceableElements.Contains(name) || !_replacedElements.Add(name))
        {
            return false;
        }

        _removedElements?.Remove(name);
        RemoveAllowedElement(name);
        return true;
    }

    /// <summary>Keeps an attribute on every element.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>True if the rules changed.</returns>
    public bool AllowAttribute(AttributeName name)
    {
        if (_allowedAttributes is null)
        {
            return _removedAttributes!.Remove(name);
        }

        if ((_keepsDataAttributes is true && IsDataAttribute(name)) || !_allowedAttributes.Add(name))
        {
            return false;
        }

        // The lists of single elements only contain what differs from the general list.
        foreach (var attributes in _allowedAttributesPerElement.Values)
        {
            attributes.Remove(name);
        }

        return true;
    }

    /// <summary>Removes an attribute from every element.</summary>
    /// <param name="name">The name of the attribute.</param>
    /// <returns>True if the rules changed.</returns>
    public bool RemoveAttribute(AttributeName name)
    {
        if (_removedAttributes?.Add(name) is false)
        {
            return false;
        }

        var isChanged = _allowedAttributes?.Remove(name) ?? true;
        foreach (var attributes in _allowedAttributesPerElement.Values)
        {
            isChanged |= attributes.Remove(name);
        }

        foreach (var attributes in _removedAttributesPerElement.Values)
        {
            attributes.Remove(name);
        }

        return isChanged;
    }

    /// <summary>Keeps the processing instructions with a target.</summary>
    /// <param name="target">
    /// The word directly after the question mark. Upper and lower case are different.
    /// </param>
    /// <returns>True if the rules changed.</returns>
    public bool AllowInstruction(string target)
    {
        return _allowedInstructions?.Add(target) ?? _removedInstructions!.Remove(target);
    }

    /// <summary>Removes the processing instructions with a target.</summary>
    /// <param name="target">
    /// The word directly after the question mark. Upper and lower case are different.
    /// </param>
    /// <returns>True if the rules changed.</returns>
    public bool RemoveInstruction(string target)
    {
        return _allowedInstructions?.Remove(target) ?? _removedInstructions!.Add(target);
    }

    /// <summary>Changes whether comments stay.</summary>
    /// <param name="keepsComments">The new value.</param>
    /// <returns>True if the rules changed.</returns>
    public bool SetKeepsComments(bool keepsComments)
    {
        var isChanged = _keepsComments != keepsComments;
        _keepsComments = keepsComments;
        return isChanged;
    }

    /// <summary>
    /// Changes whether every attribute stays whose name starts with <c>data-</c>.
    /// </summary>
    /// <param name="keepsDataAttributes">The new value.</param>
    /// <returns>
    /// True if the rules changed. The result is always false if the sanitizer has a list of removed
    /// attributes, because this value only matters for a list of allowed ones.
    /// </returns>
    public bool SetKeepsDataAttributes(bool keepsDataAttributes)
    {
        // Chromium stores the value in any case, which can lead to rules that contradict each
        // other.
        if (_allowedAttributes is null || _keepsDataAttributes == keepsDataAttributes)
        {
            return false;
        }

        _keepsDataAttributes = keepsDataAttributes;
        if (keepsDataAttributes)
        {
            _allowedAttributes.RemoveWhere(IsDataAttribute);
            foreach (var attributes in _allowedAttributesPerElement.Values)
            {
                attributes.RemoveWhere(IsDataAttribute);
            }
        }

        return true;
    }

    /// <summary>
    /// Changes whether links and forms keep URIs that start with <c>javascript:</c>.
    /// </summary>
    /// <param name="keepsJavaScriptUris">The new value.</param>
    /// <returns>True if the rules changed.</returns>
    public bool SetKeepsJavaScriptUris(bool keepsJavaScriptUris)
    {
        var isChanged = _keepsJavaScriptUris != keepsJavaScriptUris;
        _keepsJavaScriptUris = keepsJavaScriptUris;
        return isChanged;
    }

    /// <summary>
    /// Removes everything that could run a script in a browser: scripts, embedded pages and
    /// objects, event attributes and <c>javascript:</c> URIs.
    /// </summary>
    /// <returns>True if the rules for elements or attributes changed.</returns>
    public bool RemoveUnsafe()
    {
        var isChanged = false;
        foreach (var name in SanitizerPresets.UnsafeElements)
        {
            isChanged |= RemoveElement(name);
        }

        foreach (var name in SanitizerPresets.UnsafeAttributes)
        {
            isChanged |= RemoveAttribute(name);
        }

        _keepsJavaScriptUris = false;
        return isChanged;
    }

    private static HashSet<TItem>? CreateSet<TItem>(ImmutableList<TItem>? items)
    {
        return items is null
            ? null
            : new HashSet<TItem>(items);
    }

    private static ImmutableList<ElementName>? Sort(HashSet<ElementName>? elements)
    {
        return elements?
            .OrderBy(name => name.Namespace)
            .ThenBy(name => name.LocalName, StringComparer.Ordinal)
            .ToImmutableList();
    }

    private static ImmutableList<AttributeName>? Sort(HashSet<AttributeName>? attributes)
    {
        return attributes?
            .OrderBy(name => name.Namespace)
            .ThenBy(name => name.LocalName, StringComparer.Ordinal)
            .ToImmutableList();
    }

    private static ImmutableList<string>? Sort(HashSet<string>? targets)
    {
        return targets?.Order(StringComparer.Ordinal).ToImmutableList();
    }

    private static bool IsDataAttribute(AttributeName name)
    {
        return name.Namespace is MarkupNamespace.None && name.LocalName.StartsWith(DataAttributePrefix, StringComparison.Ordinal);
    }

    // Changes the attribute list of one element. The result is false if the new list is equal to
    // the old one.
    private static bool Store(Dictionary<ElementName, HashSet<AttributeName>> attributesPerElement, ElementName name, HashSet<AttributeName>? attributes)
    {
        if (attributes is null)
        {
            return attributesPerElement.Remove(name);
        }

        if (attributesPerElement.TryGetValue(name, out var oldAttributes) && oldAttributes.SetEquals(attributes))
        {
            return false;
        }

        attributesPerElement[name] = attributes;
        return true;
    }

    private void AddAllowedElements(ImmutableList<SanitizerElement> elements, HashSet<ElementName> allowedElements)
    {
        foreach (var element in elements)
        {
            allowedElements.Add(element.Name);
            Store(_allowedAttributesPerElement, element.Name, CreateSet(element.AllowedAttributes));
            Store(_removedAttributesPerElement, element.Name, CreateSet(element.RemovedAttributes));
        }
    }

    private bool RemoveAllowedElement(ElementName name)
    {
        _allowedAttributesPerElement.Remove(name);
        _removedAttributesPerElement.Remove(name);
        return _allowedElements?.Remove(name) ?? false;
    }

    private SanitizerElement CreateElementRule(ElementName name)
    {
        var allowedAttributes = Sort(_allowedAttributesPerElement.GetValueOrDefault(name));
        var removedAttributes = Sort(_removedAttributesPerElement.GetValueOrDefault(name));

        // The standard specifies an empty list for an element that only follows the general rules.
        if (allowedAttributes is null)
        {
            removedAttributes ??= [];
        }

        return new SanitizerElement(name, allowedAttributes, removedAttributes);
    }

    private bool AreAllowedAttributesValid(HashSet<AttributeName> allowedAttributes)
    {
        var keepsDataAttributes = _keepsDataAttributes is true;
        if (keepsDataAttributes && allowedAttributes.Any(IsDataAttribute))
        {
            return false;
        }

        foreach (var attributes in _allowedAttributesPerElement.Values)
        {
            if (attributes.Overlaps(allowedAttributes) || (keepsDataAttributes && attributes.Any(IsDataAttribute)))
            {
                return false;
            }
        }

        return _removedAttributesPerElement.Values.All(attributes => attributes.IsSubsetOf(allowedAttributes));
    }

    private bool AreRemovedAttributesValid(HashSet<AttributeName> removedAttributes)
    {
        foreach (var (name, attributes) in _allowedAttributesPerElement)
        {
            if (_removedAttributesPerElement.ContainsKey(name) || attributes.Overlaps(removedAttributes))
            {
                return false;
            }
        }

        return !_removedAttributesPerElement.Values.Any(attributes => attributes.Overlaps(removedAttributes));
    }
}
