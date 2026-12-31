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

using System;
using System.Buffers;
using System.Diagnostics;
using HyperText.Dom;

namespace HyperText.Parsing;

// Text in all modes. A mode returns the part of the text that belongs to the next mode.
internal sealed partial class HtmlTreeBuilder
{
    // Text made only of these does not rule out a <frameset>.
    private static readonly SearchValues<char> InvisibleCharacters = SearchValues.Create($" \t\n\f\r{HtmlTokenizer.ReplacementCharacter}");

    private static ReadOnlySpan<char> TrimWhiteSpace(ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExcept(AsciiWhiteSpace.Characters);
        return length < 0
            ? []
            : text[length..];
    }

    private void ProcessText(ReadOnlySpan<char> text)
    {
        if (IsForeignText())
        {
            InsertVisibleText(text);
            return;
        }

        if (_skipsLeadingLineBreak)
        {
            _skipsLeadingLineBreak = false;
            if (text[0] is '\n')
            {
                text = text[1..];
            }
        }

        while (!text.IsEmpty)
        {
            text = ProcessTextInMode(text);
        }
    }

    private ReadOnlySpan<char> ProcessTextInMode(ReadOnlySpan<char> text)
    {
        switch (_insertionMode)
        {
            case HtmlInsertionMode.Initial:
            case HtmlInsertionMode.BeforeHtml:
            case HtmlInsertionMode.BeforeHead:
                return ProcessTextBeforeHead(text);
            case HtmlInsertionMode.InHead:
            case HtmlInsertionMode.InHeadNoscript:
            case HtmlInsertionMode.AfterHead:
                return ProcessTextAroundHead(text);
            case HtmlInsertionMode.InTemplateContents:
            case HtmlInsertionMode.InBody:
            case HtmlInsertionMode.InCaption:
            case HtmlInsertionMode.InCell:
                InsertTextInBody(text);
                return [];
            case HtmlInsertionMode.Text:
                _site.InsertText(text);
                return [];
            case HtmlInsertionMode.InTable:
            case HtmlInsertionMode.InTableBody:
            case HtmlInsertionMode.InRow:
                return ProcessTextInTable(text);
            case HtmlInsertionMode.InTableText:
                _pendingTableText.Append(text);
                return [];
            case HtmlInsertionMode.InColumnGroup:
                return ProcessTextInColumnGroup(text);
            case HtmlInsertionMode.AfterBody:
            case HtmlInsertionMode.AfterAfterBody:
                return ProcessTextAfterBody(text);
            case HtmlInsertionMode.InFrameset:
            case HtmlInsertionMode.AfterFrameset:
                InsertOnlyWhiteSpace(text);
                return [];
            case HtmlInsertionMode.AfterAfterFrameset:
                if (text.ContainsAny(AsciiWhiteSpace.Characters))
                {
                    _site.ReconstructActiveFormattingElements();
                    InsertOnlyWhiteSpace(text);
                }

                return [];
            default:
                throw new UnreachableException();
        }
    }

    // White space at the start of a document is dropped.
    private ReadOnlySpan<char> ProcessTextBeforeHead(ReadOnlySpan<char> text)
    {
        var rest = TrimWhiteSpace(text);
        if (rest.IsEmpty)
        {
            return rest;
        }

        if (_insertionMode is HtmlInsertionMode.Initial)
        {
            LeaveInitial();
        }
        else if (_insertionMode is HtmlInsertionMode.BeforeHtml)
        {
            InsertMissingHtml();
        }
        else
        {
            InsertMissingHead();
        }

        return rest;
    }

    private ReadOnlySpan<char> ProcessTextAroundHead(ReadOnlySpan<char> text)
    {
        var rest = InsertLeadingWhiteSpace(text);
        if (rest.IsEmpty)
        {
            return rest;
        }

        if (_insertionMode is HtmlInsertionMode.InHead)
        {
            LeaveHead();
        }
        else if (_insertionMode is HtmlInsertionMode.InHeadNoscript)
        {
            LeaveHeadNoscript();
        }
        else
        {
            InsertMissingBody();
        }

        return rest;
    }

    private ReadOnlySpan<char> ProcessTextInTable(ReadOnlySpan<char> text)
    {
        if (_openElements.Current.Tag is HtmlTag.Table or HtmlTag.Tbody or HtmlTag.Tfoot or HtmlTag.Thead or HtmlTag.Tr)
        {
            _originalInsertionMode = _insertionMode;
            _insertionMode = HtmlInsertionMode.InTableText;
            return text;
        }

        _site.RedirectsToFosterParent = true;
        InsertTextInBody(text);
        _site.RedirectsToFosterParent = false;
        return [];
    }

    // White space between the parts of a table stays there. If the text has anything else in it,
    // all of it moves in front of the table.
    private void FinishTableText()
    {
        var text = _pendingTableText.Text;
        if (text.ContainsAnyExcept(AsciiWhiteSpace.Characters))
        {
            _site.RedirectsToFosterParent = true;
            _site.ReconstructActiveFormattingElements();
            _site.InsertText(text);
            _site.RedirectsToFosterParent = false;
            _allowsFrameset = false;
        }
        else
        {
            _site.InsertText(text);
        }

        _pendingTableText.Clear();
        _insertionMode = _originalInsertionMode;
    }

    private ReadOnlySpan<char> ProcessTextInColumnGroup(ReadOnlySpan<char> text)
    {
        var rest = InsertLeadingWhiteSpace(text);
        if (rest.IsEmpty || CloseColumnGroup())
        {
            return rest;
        }

        // In a fragment for the content of a <colgroup>, other text is dropped.
        var length = rest.IndexOfAny(AsciiWhiteSpace.Characters);
        return length < 0
            ? []
            : rest[length..];
    }

    // Text after </body> goes back into the body.
    private ReadOnlySpan<char> ProcessTextAfterBody(ReadOnlySpan<char> text)
    {
        var rest = InsertLeadingWhiteSpace(text);
        if (!rest.IsEmpty)
        {
            _insertionMode = HtmlInsertionMode.InBody;
        }

        return rest;
    }

    private void InsertTextInBody(ReadOnlySpan<char> text)
    {
        _site.ReconstructActiveFormattingElements();
        InsertVisibleText(text);
    }

    private void InsertVisibleText(ReadOnlySpan<char> text)
    {
        _site.InsertText(text);
        if (_allowsFrameset && text.ContainsAnyExcept(InvisibleCharacters))
        {
            _allowsFrameset = false;
        }
    }

    private ReadOnlySpan<char> InsertLeadingWhiteSpace(ReadOnlySpan<char> text)
    {
        var rest = TrimWhiteSpace(text);
        var whiteSpace = text[..^rest.Length];
        if (!whiteSpace.IsEmpty)
        {
            _site.InsertText(whiteSpace);
        }

        return rest;
    }

    // Everything else is dropped.
    private void InsertOnlyWhiteSpace(ReadOnlySpan<char> text)
    {
        var rest = text;
        while (!rest.IsEmpty)
        {
            rest = InsertLeadingWhiteSpace(rest);
            var length = rest.IndexOfAny(AsciiWhiteSpace.Characters);
            rest = length < 0
                ? []
                : rest[length..];
        }
    }
}
