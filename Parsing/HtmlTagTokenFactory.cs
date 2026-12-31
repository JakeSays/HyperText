/*
 * Copyright (C) 2013 Google, Inc. All Rights Reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// Turns the text of a start tag into name objects and a shared set of attributes.
internal sealed class HtmlTagTokenFactory
{
    // From this number on, duplicates are found with a hash set. A tag can have any number of
    // attributes.
    private const int HashedAttributeCount = 10;

    private readonly Document _document;
    private readonly List<ElementAttribute> _attributes = [];

    public HtmlTagTokenFactory(Document document)
    {
        _document = document;
    }

    public HtmlTagToken Create(HtmlToken token)
    {
        var name = _document.GetElementName(MarkupNamespace.Html, token.Name);
        if (token.AttributeCount == 0)
        {
            return new HtmlTagToken(name, AttributeSet.Empty, token.IsSelfClosing);
        }

        _attributes.Clear();
        ReadAttributes(token);
        var attributes = _document.GetSharedAttributes(CollectionsMarshal.AsSpan(_attributes));
        return new HtmlTagToken(name, attributes, token.IsSelfClosing);
    }

    // The first of several attributes with the same name wins.
    private void ReadAttributes(HtmlToken token)
    {
        var hashedNames = token.AttributeCount >= HashedAttributeCount
            ? new HashSet<AttributeName>(token.AttributeCount)
            : null;
        for (var i = 0; i < token.AttributeCount; i++)
        {
            var text = token.GetAttributeName(i);
            if (text.IsEmpty)
            {
                continue;
            }

            var name = _document.GetAttributeName(text);
            var isNew = hashedNames is null
                ? !HasAttribute(name)
                : hashedNames.Add(name);
            if (isNew)
            {
                var value = _document.GetSharedString(token.GetAttributeValue(i));
                var attribute = new ElementAttribute(name, value);
                _attributes.Add(attribute);
            }
        }
    }

    private bool HasAttribute(AttributeName name)
    {
        foreach (var attribute in _attributes)
        {
            if (attribute.Name.Equals(name))
            {
                return true;
            }
        }

        return false;
    }
}
