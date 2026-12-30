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

using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Templates and the mode InTemplateContents.
internal sealed partial class HtmlTreeBuilder
{
    // The first tag in a template decides which mode its content needs.
    private static HtmlInsertionMode GetTemplateInsertionMode(HtmlTag tag)
    {
        if (tag is HtmlTag.Col)
        {
            return HtmlInsertionMode.InColumnGroup;
        }

        if (tag is HtmlTag.Caption or HtmlTag.Colgroup or HtmlTag.Tbody or HtmlTag.Tfoot or HtmlTag.Thead)
        {
            return HtmlInsertionMode.InTable;
        }

        if (tag is HtmlTag.Tr)
        {
            return HtmlInsertionMode.InTableBody;
        }

        return tag is HtmlTag.Td or HtmlTag.Th
            ? HtmlInsertionMode.InRow
            : HtmlInsertionMode.InBody;
    }

    private void InsertTemplate(in HtmlTagToken token)
    {
        _activeFormattingElements.AddMarker();
        _site.InsertTemplate(token, _options.AllowsShadowRoots);
        _allowsFrameset = false;
        _templateInsertionModes.Add(HtmlInsertionMode.InTemplateContents);
        _insertionMode = HtmlInsertionMode.InTemplateContents;
    }

    // The result is true if a template was open.
    private bool CloseTemplate()
    {
        if (!_openElements.HasTemplate())
        {
            return false;
        }

        var index = _openElements.LastIndexOf(HtmlTag.Template);
        var template = (TemplateElement)_openElements[index].Node;
        _openElements.PopUntilPopped(HtmlTag.Template);
        _site.FinishTemplate(template);
        _activeFormattingElements.ClearToLastMarker();
        _templateInsertionModes.RemoveAt(_templateInsertionModes.Count - 1);
        ResetInsertionMode();
        return true;
    }

    // At the end, templates are closed one after the other from the inside out.
    private TokenDisposition CloseTemplateAtEndOfFile()
    {
        return CloseTemplate()
            ? TokenDisposition.Reprocess
            : TokenDisposition.Done;
    }

    private TokenDisposition ProcessStartTagInTemplateContents(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Template or HtmlTag.Link or HtmlTag.Script or HtmlTag.Style or HtmlTag.Meta)
        {
            ProcessHeadContent(token);
            return TokenDisposition.Done;
        }

        _insertionMode = GetTemplateInsertionMode(token.Tag);
        _templateInsertionModes[^1] = _insertionMode;
        return TokenDisposition.Reprocess;
    }

    // Until the first start tag, a template has nothing else that could end.
    private TokenDisposition ProcessEndTagInTemplateContents(HtmlTag tag)
    {
        if (tag is HtmlTag.Template)
        {
            CloseTemplate();
        }

        return TokenDisposition.Done;
    }
}
