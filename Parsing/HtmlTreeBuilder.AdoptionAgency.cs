/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 * Copyright (C) 2011, 2014 Apple Inc. All rights reserved.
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

using System.Diagnostics;
using HyperText.Dom;

namespace HyperText.Parsing;

// The repair of misnested formatting. For "<b>one<p>two</b>three</p>", the result is a <b> around
// "one" and another one around "two" inside of the paragraph. The HTML Standard calls this the
// adoption agency algorithm.
internal sealed partial class HtmlTreeBuilder
{
    // The standard sets both limits, because the work could otherwise grow with the square of the
    // input.
    private const int MaximumRepairCount = 8;
    private const int MaximumRepeatedElementCount = 3;

    private void RunAdoptionAgency(ElementName name)
    {
        if (_openElements.Current.Node is Element current && current.Name.LocalName == name.LocalName && !_activeFormattingElements.Contains(current))
        {
            _openElements.Pop();
            return;
        }

        for (var i = 0; i < MaximumRepairCount; i++)
        {
            if (_activeFormattingElements.FindLast(name) is not { } formattingElement)
            {
                CloseOther(name);
                return;
            }

            if (!RepairFormattingElement(formattingElement))
            {
                return;
            }
        }
    }

    // The result is true if a block was open inside of the element. The element then continues
    // inside of the block, and the next repair handles that part.
    private bool RepairFormattingElement(Element formattingElement)
    {
        var formattingIndex = _openElements.IndexOf(formattingElement);
        if (formattingIndex < 0)
        {
            _activeFormattingElements.Remove(formattingElement);
            return false;
        }

        if (!_openElements.IsInScope(formattingElement))
        {
            return false;
        }

        // The outermost block inside of the formatting element. The standard calls it the furthest
        // block, seen from the current element.
        var blockIndex = _openElements.IndexOfNextSpecial(formattingIndex);
        if (blockIndex < 0)
        {
            _openElements.PopUntilPopped(formattingElement);
            _activeFormattingElements.Remove(formattingElement);
            return false;
        }

        // Only an element can be above another entry of the stack.
        var block = (Element)_openElements[blockIndex].Node;
        var lastElement = RepeatInnerElements(formattingIndex, blockIndex, out var predecessor);
        if (lastElement is not null)
        {
            _site.MoveIntoOpenElement(lastElement, _openElements[formattingIndex - 1]);
        }

        // The content of the block gets a formatting element of its own.
        var copy = _site.CreateCopy(formattingElement);
        var action = _site.Sanitize(copy);
        if (predecessor is null)
        {
            _activeFormattingElements.Replace(formattingElement, copy);
        }
        else
        {
            _activeFormattingElements.ReplaceAfter(formattingElement, copy, predecessor);
        }

        _openElements.RemoveAt(formattingIndex);
        var newBlockIndex = _openElements.IndexOf(block);
        Debug.Assert(newBlockIndex > 0, "The block stays open.");
        _openElements.InsertAt(newBlockIndex + 1, copy);

        // If the sanitizer replaces the formatting element, the content simply stays in the block.
        // If the sanitizer drops the element, the content disappears with it.
        if (action is not SanitizerAction.Replace)
        {
            _site.MoveContent(block, copy);
        }

        if (action is SanitizerAction.Keep)
        {
            _site.MoveIntoElement(copy, block);
        }

        return true;
    }

    // Repeats the elements between the formatting element and the block, so that they continue
    // around the block. Returns the outermost of them, or the block if there are none. The result
    // is null if the sanitizer removes that element. The predecessor is the innermost repeated
    // element, or null.
    private Element? RepeatInnerElements(int formattingIndex, int blockIndex, out Element? predecessor)
    {
        predecessor = null;
        var block = (Element)_openElements[blockIndex].Node;
        var lastElement = _site.Sanitize(block) is SanitizerAction.Keep
            ? block
            : null;
        for (var i = blockIndex - 1; i > formattingIndex; i--)
        {
            var element = (Element)_openElements[i].Node;
            var isActive = _activeFormattingElements.Contains(element);
            var isBeyondLimit = blockIndex - i > MaximumRepeatedElementCount;
            if (isActive && isBeyondLimit)
            {
                _activeFormattingElements.Remove(element);
            }

            if (!isActive || isBeyondLimit)
            {
                _openElements.RemoveAt(i);
                continue;
            }

            var copy = _site.CreateCopy(element);
            var action = _site.Sanitize(copy);
            _activeFormattingElements.Replace(element, copy);
            _openElements.ReplaceAt(i, copy);
            if (lastElement == block)
            {
                predecessor = copy;
            }

            lastElement = MoveIntoCopy(lastElement, copy, action);
        }

        return lastElement;
    }

    // Returns the element that has to move next.
    private Element? MoveIntoCopy(Element? element, Element copy, SanitizerAction action)
    {
        switch (action)
        {
            case SanitizerAction.Keep:
                if (element is not null)
                {
                    _site.MoveIntoElement(element, copy);
                }

                return copy;
            case SanitizerAction.Drop:
                if (element is not null)
                {
                    HtmlConstructionSite.RemoveFromParent(element);
                }

                return null;
            case SanitizerAction.Replace:
                return element;
            default:
                throw new UnreachableException();
        }
    }
}
