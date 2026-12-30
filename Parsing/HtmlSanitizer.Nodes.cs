// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// The part of the sanitizer that the parser calls for each node.
public sealed partial class HtmlSanitizer
{
    private const string JavaScriptScheme = "javascript:";
    private const string LinkAttribute = "href";

    // Characters that cannot be a part of the attribute that an SVG animation changes.
    private const string InvalidPrefixCharacters = "\0\t\n\f\r />";

    private static readonly AttributeName AnimatedAttribute = AttributeName.Create(MarkupNamespace.None, "attributeName");

    internal bool ReplacesElements => _replacedElements.Count > 0;

    internal SanitizerAction GetAction(Node node)
    {
        switch (node.Kind)
        {
            case NodeKind.Element:
                return GetElementAction(((Element)node).Name);
            case NodeKind.Comment:
                return GetAction(_keepsComments);
            case NodeKind.ProcessingInstruction:
                var target = ((ProcessingInstruction)node).Target;
                return GetAction(_allowedInstructions?.Contains(target) ?? !_removedInstructions!.Contains(target));
            case NodeKind.Text:
            case NodeKind.DocumentType:
                return SanitizerAction.Keep;
            case NodeKind.Document:
            case NodeKind.DocumentFragment:
            default:
                throw new ArgumentOutOfRangeException(nameof(node), node.Kind, "The parser does not insert such a node.");
        }
    }

    // For an element that stays.
    internal void RemoveAttributes(Element element)
    {
        var entries = element.Attributes.Entries;
        if (entries.IsEmpty)
        {
            return;
        }

        var allowed = _allowedAttributesPerElement.GetValueOrDefault(element.Name);
        var removed = _removedAttributesPerElement.GetValueOrDefault(element.Name);
        var remainingEntries = new List<ElementAttribute>(entries.Length);
        foreach (var entry in entries)
        {
            if (KeepsAttribute(entry.Name, allowed, removed) && (_keepsJavaScriptAddresses || !LeadsToScript(element.Name, entry)))
            {
                remainingEntries.Add(entry);
            }
        }

        if (remainingEntries.Count < entries.Length)
        {
            element.Attributes = element.Document.GetSharedAttributes(CollectionsMarshal.AsSpan(remainingEntries));
        }
    }

    private static SanitizerAction GetAction(bool isKept)
    {
        return isKept
            ? SanitizerAction.Keep
            : SanitizerAction.Drop;
    }

    private SanitizerAction GetElementAction(ElementName name)
    {
        return _replacedElements.Contains(name)
            ? SanitizerAction.Replace
            : GetAction(_allowedElements?.Contains(name) ?? !_removedElements!.Contains(name));
    }

    private bool KeepsAttribute(AttributeName name, HashSet<AttributeName>? allowedForElement, HashSet<AttributeName>? removedForElement)
    {
        if (removedForElement?.Contains(name) is true)
        {
            return false;
        }

        if (_allowedAttributes?.Contains(name) is true || allowedForElement?.Contains(name) is true)
        {
            return true;
        }

        if (_allowedAttributes is null)
        {
            return allowedForElement is null && !_removedAttributes!.Contains(name);
        }

        return _keepsDataAttributes is true && IsDataAttribute(name);
    }

    // Whether a browser could run a script because of the attribute, when the user follows a link or sends a form.
    private static bool LeadsToScript(ElementName element, ElementAttribute attribute)
    {
        if (element.Namespace is MarkupNamespace.Html)
        {
            return attribute.Name.Attribute == GetAddressAttribute(element.Tag) && IsJavaScriptAddress(attribute.Value);
        }

        if (element.Namespace is MarkupNamespace.MathMl || element.Equals(SvgElementNames.A))
        {
            var isLink = attribute.Name.Attribute is HtmlAttribute.Href || attribute.Name.Equals(ForeignAttributeNames.XLinkHref);
            return isLink && IsJavaScriptAddress(attribute.Value);
        }

        // An animation could change the address of a link later.
        var isAnimation = element.Equals(SvgElementNames.Animate) || element.Equals(SvgElementNames.AnimateTransform) || element.Equals(SvgElementNames.Set);
        return isAnimation && attribute.Name.Equals(AnimatedAttribute) && IsLinkAttribute(attribute.Value);
    }

    // Returns null for an element that does not lead anywhere.
    private static HtmlAttribute? GetAddressAttribute(HtmlTag tag)
    {
        switch (tag)
        {
            case HtmlTag.A:
            case HtmlTag.Area:
            case HtmlTag.Base:
                return HtmlAttribute.Href;
            case HtmlTag.Button:
            case HtmlTag.Input:
                return HtmlAttribute.Formaction;
            case HtmlTag.Form:
                return HtmlAttribute.Action;
            case HtmlTag.Iframe:
                return HtmlAttribute.Src;
            default:
                return null;
        }
    }

    // Browsers skip spaces and control characters in front of an address, and tabs and line breaks everywhere.
    private static bool IsJavaScriptAddress(string address)
    {
        var matchedLength = 0;
        foreach (var character in address)
        {
            var isSkipped = character is '\t' or '\n' or '\r' || (matchedLength == 0 && character <= ' ');
            if (isSkipped)
            {
                continue;
            }

            if (char.ToLowerInvariant(character) != JavaScriptScheme[matchedLength] || !char.IsAscii(character))
            {
                return false;
            }

            matchedLength++;
            if (matchedLength == JavaScriptScheme.Length)
            {
                return true;
            }
        }

        return false;
    }

    // Any prefix counts, because it could stand for the namespace of links.
    private static bool IsLinkAttribute(string qualifiedName)
    {
        var colonIndex = qualifiedName.IndexOf(':');
        if (colonIndex < 0)
        {
            return qualifiedName is LinkAttribute;
        }

        var prefix = qualifiedName.AsSpan(0, colonIndex);
        return !prefix.IsEmpty && !prefix.ContainsAny(InvalidPrefixCharacters) && qualifiedName.AsSpan(colonIndex + 1) is LinkAttribute;
    }
}
