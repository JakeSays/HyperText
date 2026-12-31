/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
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
 * THIS SOFTWARE IS PROVIDED BY GOOGLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL GOOGLE INC. OR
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
using System.Diagnostics;
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// The formatting elements, such as <b> and <font>, that lack an end tag so far. They are created
// again where a block ends inside of them.
internal sealed class ActiveFormattingElements
{
    // A further equal element replaces the earliest one.
    private const int MaximumEqualCount = 3;

    // Below this number, comparing attributes one by one is faster than building a set.
    private const int HashedAttributeCount = 10;

    // Null is a marker. Formatting outside of a table cell or template does not continue inside.
    private readonly List<Element?> _entries = [];

    // The attributes in the markup, for the elements that lost some of them to a sanitizer. These
    // attributes still decide which elements are equal.
    private readonly Dictionary<Element, AttributeSet> _originalAttributes = [];

    public int Count => _entries.Count;

    public Element? this[int index] => _entries[index];

    public void Add(Element element, AttributeSet originalAttributes)
    {
        StoreOriginalAttributes(element, originalAttributes);
        RemoveExcessCopies(element);
        _entries.Add(element);
    }

    public AttributeSet GetOriginalAttributes(Element element)
    {
        return _originalAttributes.GetValueOrDefault(element, element.Attributes);
    }

    public void AddMarker()
    {
        _entries.Add(null);
    }

    public void ClearToLastMarker()
    {
        // The marker itself is removed too. If it is missing, the list is cleared completely.
        var index = _entries.LastIndexOf(null);
        var newCount = index >= 0
            ? index
            : 0;
        _entries.RemoveRange(newCount, _entries.Count - newCount);
    }

    // Searches back to the last marker.
    public Element? FindLast(ElementName name)
    {
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (entry is null)
            {
                return null;
            }

            if (entry.Name.Equals(name))
            {
                return entry;
            }
        }

        return null;
    }

    public bool Contains(Element element)
    {
        return LastIndexOf(element) >= 0;
    }

    public void Remove(Element element)
    {
        var index = LastIndexOf(element);
        if (index >= 0)
        {
            _entries.RemoveAt(index);
        }
    }

    public void Replace(Element element, Element replacement)
    {
        var index = LastIndexOf(element);
        Debug.Assert(index >= 0, "The element is not in the list.");
        ReplaceAt(index, replacement);
    }

    public void ReplaceAt(int index, Element replacement)
    {
        // Only elements are replaced, never markers.
        StoreOriginalAttributes(replacement, GetOriginalAttributes(_entries[index]!));
        _entries[index] = replacement;
    }

    // Removes the element and puts the replacement after another one.
    public void ReplaceAfter(Element element, Element replacement, Element predecessor)
    {
        var index = LastIndexOf(predecessor);
        Debug.Assert(index >= 0, "The predecessor is not in the list.");
        StoreOriginalAttributes(replacement, GetOriginalAttributes(element));
        _entries.Insert(index + 1, replacement);
        Remove(element);
    }

    private void StoreOriginalAttributes(Element element, AttributeSet originalAttributes)
    {
        if (element.Attributes != originalAttributes)
        {
            _originalAttributes[element] = originalAttributes;
        }
    }

    // The method of the list calls Equals for each entry, which is several times slower in a long
    // list.
    private int LastIndexOf(Element element)
    {
        var entries = CollectionsMarshal.AsSpan(_entries);
        for (var i = entries.Length - 1; i >= 0; i--)
        {
            if (entries[i] == element)
            {
                return i;
            }
        }

        return -1;
    }

    private void RemoveExcessCopies(Element element)
    {
        var equalCount = 0;
        var attributes = GetOriginalAttributes(element);
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            if (entry is null)
            {
                return;
            }

            if (!entry.Name.Equals(element.Name) || !HaveEqualAttributes(GetOriginalAttributes(entry), attributes))
            {
                continue;
            }

            // The list never has more equal entries than the maximum, so there is nothing left to
            // find after this one.
            equalCount++;
            if (equalCount == MaximumEqualCount)
            {
                _entries.RemoveAt(i);
                return;
            }
        }
    }

    // The order of the attributes does not matter.
    private static bool HaveEqualAttributes(AttributeSet first, AttributeSet second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first.Entries.Length != second.Entries.Length)
        {
            return false;
        }

        if (first.Entries.Length >= HashedAttributeCount)
        {
            var entries = new HashSet<ElementAttribute>(first.Entries);
            return entries.SetEquals(second.Entries);
        }

        foreach (var entry in first.Entries)
        {
            if (second.GetValue(entry.Name) != entry.Value)
            {
                return false;
            }
        }

        return true;
    }
}
