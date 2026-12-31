/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 * Copyright (C) 2011 Apple Inc. All rights reserved.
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

using System;
using System.Diagnostics;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// The elements whose end tag is still to come, with the root at index 0 and the current element at
// the end. Blink uses a linked list here.
internal sealed class OpenElementStack
{
    private const int InitialCapacity = 64;

    // The number of open elements for each tag. An end tag for an element that is not open is a
    // common mistake, and the count shows it immediately.
    private readonly int[] _tagCounts = new int[Enum.GetValues<HtmlTag>().Length];

    private readonly HtmlSanitizer? _sanitizer;

    private OpenElement[] _entries = new OpenElement[InitialCapacity];

    public int Count { get; private set; }

    // The <body>, if it is open. It always directly follows the root.
    public Element? Body { get; private set; }

    public ref readonly OpenElement this[int index]
    {
        get
        {
            Debug.Assert(index >= 0 && index < Count, "The index is outside of the stack.");
            return ref _entries[index];
        }
    }

    // The stack always has a root while tokens are processed, except before <html>.
    public ref readonly OpenElement Current => ref this[Count - 1];

    public ContainerNode Root => _entries[0].Node;

    public bool IsAtRoot => Count == 1;

    public bool HasParagraphInButtonScope => Current.HasParagraphInButtonScope;

    public OpenElementStack(HtmlSanitizer? sanitizer)
    {
        _sanitizer = sanitizer;
    }

    public void PushRoot(DocumentFragment fragment)
    {
        var entry = new OpenElement(fragment);
        Insert(Count, entry);
    }

    public void Push(Element element)
    {
        var entry = CreateEntry(element);
        if (entry.Tag is HtmlTag.Body)
        {
            Body = element;
        }

        Insert(Count, entry);
    }

    public void Pop()
    {
        Debug.Assert(Count > 1, "The root stays open until the end.");
        Count--;
        _tagCounts[(int)_entries[Count].Tag]--;
    }

    public void PopBody()
    {
        Debug.Assert(Current.Node == Body, "The body has to be the current element.");
        Body = null;
        Pop();
    }

    public void PopAll()
    {
        Count = 0;
        Body = null;
        Array.Clear(_tagCounts);
    }

    public void PopUntil(HtmlTag tag)
    {
        while (Current.Tag != tag)
        {
            Pop();
        }
    }

    public void PopUntilPopped(HtmlTag tag)
    {
        PopUntil(tag);
        Pop();
    }

    public void PopUntil(Element element)
    {
        while (Current.Node != element)
        {
            Pop();
        }
    }

    public void PopUntilPopped(Element element)
    {
        PopUntil(element);
        Pop();
    }

    public void PopUntilHeadingPopped()
    {
        PopUntilBoundary(ElementTraits.Heading);
        Pop();
    }

    public void PopToTableContext()
    {
        PopUntilBoundary(ElementTraits.TableScopeBoundary);
    }

    public void PopToTableBodyContext()
    {
        PopUntilBoundary(ElementTraits.TableBodyScopeBoundary);
    }

    public void PopToTableRowContext()
    {
        PopUntilBoundary(ElementTraits.TableRowScopeBoundary);
    }

    // Leaves SVG or MathML, up to an element whose content follows the HTML rules.
    public void PopToHtmlContent()
    {
        PopUntilBoundary(ElementTraits.Html | ElementTraits.MathMlTextIntegrationPoint | ElementTraits.HtmlIntegrationPoint);
    }

    // Closes elements such as <p> and <li>, whose end tags can be missing.
    public void PopImplied()
    {
        while (Current.Has(ElementTraits.ImpliedEndTag))
        {
            Pop();
        }
    }

    public void PopImpliedExcept(HtmlTag tag)
    {
        while (Current.Has(ElementTraits.ImpliedEndTag) && Current.Tag != tag)
        {
            Pop();
        }
    }

    public void Remove(Element element)
    {
        var index = IndexOf(element);
        Debug.Assert(index > 0, "The element has to be open, and the root cannot be removed.");
        RemoveAt(index);
    }

    public void RemoveAt(int index)
    {
        Count--;
        _tagCounts[(int)_entries[index].Tag]--;
        Array.Copy(_entries, index + 1, _entries, index, Count - index);
        UpdateInheritedValues(index);
    }

    public void InsertAt(int index, Element element)
    {
        var entry = CreateEntry(element);
        Insert(index, entry);
    }

    public void ReplaceAt(int index, Element element)
    {
        _tagCounts[(int)_entries[index].Tag]--;
        _tagCounts[(int)element.Tag]++;
        _entries[index] = CreateEntry(element);
        UpdateInheritedValues(index);
    }

    // For a replaced element whose content does not go into the next entry below.
    public void SetHasReplacedLocation(Element element)
    {
        var index = IndexOf(element);
        _entries[index].HasReplacedLocation = true;
        UpdateInheritedValues(index);
    }

    // The result is -1 if the element is not open.
    public int IndexOf(Element element)
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            if (_entries[i].Node == element)
            {
                return i;
            }
        }

        return -1;
    }

    public int LastIndexOf(HtmlTag tag)
    {
        if (!IsOpen(tag))
        {
            return -1;
        }

        for (var i = Count - 1; i >= 0; i--)
        {
            if (_entries[i].Tag == tag)
            {
                return i;
            }
        }

        return -1;
    }

    // Searches back to the last special element, which is included. The result is -1 if the name is
    // not there.
    public int LastIndexInSpecial(ElementName name)
    {
        if (!IsOpen(name.Tag))
        {
            return -1;
        }

        for (var i = Count - 1; i >= 0; i--)
        {
            ref readonly var entry = ref _entries[i];
            if (entry.Name is { } entryName && entryName.Equals(name))
            {
                return i;
            }

            if (entry.Has(ElementTraits.Special))
            {
                return -1;
            }
        }

        return -1;
    }

    // Searches the SVG and MathML elements after the last HTML element. The result is -1 if the
    // name is not there.
    public int LastIndexInForeignContent(string localName)
    {
        ElementName? lastName = null;
        for (var i = Count - 1; !_entries[i].Has(ElementTraits.Html); i--)
        {
            // Neighbors often have the same name, and comparing references is much faster than
            // comparing text.
            var name = _entries[i].Name;
            if (ReferenceEquals(name, lastName))
            {
                continue;
            }

            if (name?.LocalName == localName)
            {
                return i;
            }

            lastName = name;
        }

        return -1;
    }

    public bool Contains(Element element)
    {
        return IndexOf(element) >= 0;
    }

    public bool HasTemplate()
    {
        return IsOpen(HtmlTag.Template);
    }

    public bool IsInScope(HtmlTag tag)
    {
        return IsInScope(tag, ElementTraits.ScopeBoundary);
    }

    public bool IsInListItemScope(HtmlTag tag)
    {
        return IsInScope(tag, ElementTraits.ListItemScopeBoundary);
    }

    public bool IsInTableScope(HtmlTag tag)
    {
        return IsInScope(tag, ElementTraits.TableScopeBoundary);
    }

    public bool IsInScope(Element element)
    {
        for (var i = Count - 1; i >= 0; i--)
        {
            ref readonly var entry = ref _entries[i];
            if (entry.Node == element)
            {
                return true;
            }

            if (entry.Has(ElementTraits.ScopeBoundary))
            {
                return false;
            }
        }

        throw new UnreachableException();
    }

    public bool HasHeadingInScope()
    {
        return FindFirst(ElementTraits.Heading | ElementTraits.ScopeBoundary).Has(ElementTraits.Heading);
    }

    // Whether a <tbody>, <thead> or <tfoot> is open in the current table.
    public bool HasTableSectionInTableScope()
    {
        return FindFirst(ElementTraits.TableBodyScopeBoundary | ElementTraits.TableScopeBoundary).Tag is HtmlTag.Tbody or HtmlTag.Thead or HtmlTag.Tfoot;
    }

    // Finds the special element that comes directly after an entry, not counting others. The result
    // is -1 if every later entry is an ordinary element.
    public int IndexOfNextSpecial(int index)
    {
        for (var i = index + 1; i < Count; i++)
        {
            if (_entries[i].Has(ElementTraits.Special))
            {
                return i;
            }
        }

        return -1;
    }

    // For the value Unknown, the result is true if any element with an unknown tag is open.
    private bool IsOpen(HtmlTag tag)
    {
        return _tagCounts[(int)tag] > 0;
    }

    private void PopUntilBoundary(ElementTraits traits)
    {
        while (!Current.Has(traits))
        {
            Pop();
        }
    }

    private bool IsInScope(HtmlTag tag, ElementTraits boundary)
    {
        Debug.Assert(tag is not HtmlTag.Unknown, "Different unknown tags have the same enum value.");
        if (!IsOpen(tag))
        {
            return false;
        }

        for (var i = Count - 1; i >= 0; i--)
        {
            ref readonly var entry = ref _entries[i];
            if (entry.Tag == tag)
            {
                return true;
            }

            if (entry.Has(boundary))
            {
                return false;
            }
        }

        // The root is a boundary of every scope.
        throw new UnreachableException();
    }

    private ref readonly OpenElement FindFirst(ElementTraits traits)
    {
        var index = Count - 1;
        while (!_entries[index].Has(traits))
        {
            index--;
        }

        return ref _entries[index];
    }

    // The content of a template is outside of the tree. It disappears with a replaced template, so
    // the element does not count as replaced here.
    private OpenElement CreateEntry(Element element)
    {
        var isReplaced = _sanitizer is { ReplacesElements: true } && element is not TemplateElement && _sanitizer.GetAction(element) is SanitizerAction.Replace;
        return new OpenElement(element, isReplaced);
    }

    private void Insert(int index, OpenElement entry)
    {
        if (Count == _entries.Length)
        {
            Array.Resize(ref _entries, 2 * _entries.Length);
        }

        Array.Copy(_entries, index, _entries, index + 1, Count - index);
        _entries[index] = entry;
        _tagCounts[(int)entry.Tag]++;
        Count++;
        UpdateInheritedValues(index);
    }

    // Each entry depends on the one below it, so a change affects everything above.
    private void UpdateInheritedValues(int startIndex)
    {
        for (var i = startIndex; i < Count; i++)
        {
            ref var entry = ref _entries[i];
            var isInherited = i > 0 && !entry.Has(ElementTraits.ButtonScopeBoundary) && _entries[i - 1].HasParagraphInButtonScope;
            entry.HasParagraphInButtonScope = isInherited || entry.Tag is HtmlTag.P;
            entry.ContentIndex = i > 0 && entry.IsReplaced && !entry.HasReplacedLocation
                ? _entries[i - 1].ContentIndex
                : i;
        }
    }
}
