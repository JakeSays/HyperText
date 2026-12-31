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

// The modes after the body, and those of the <frameset> that old documents can have instead:
// AfterBody, AfterAfterBody, InFrameset, AfterFrameset and AfterAfterFrameset.
internal sealed partial class HtmlTreeBuilder
{
    private static readonly TagActions<FramesetStartTagAction> FramesetStartTagActions = new TagActions<FramesetStartTagAction>()
        .Add(FramesetStartTagAction.Html, HtmlTag.Html)
        .Add(FramesetStartTagAction.Frameset, HtmlTag.Frameset)
        .Add(FramesetStartTagAction.Frame, HtmlTag.Frame)
        .Add(FramesetStartTagAction.Noframes, HtmlTag.Noframes);

    private enum FramesetStartTagAction
    {
        AnyOther,
        Html,
        Frameset,
        Frame,
        Noframes,
    }

    private void InsertFrameset(in HtmlTagToken token)
    {
        _site.InsertElement(token);
        _insertionMode = HtmlInsertionMode.InFrameset;
    }

    // Content after </body> goes back into the body.
    private TokenDisposition ProcessStartTagAfterBody(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Html)
        {
            MergeHtml(token);
            return TokenDisposition.Done;
        }

        _insertionMode = HtmlInsertionMode.InBody;
        return TokenDisposition.Reprocess;
    }

    private TokenDisposition ProcessStartTagInFrameset(in HtmlTagToken token)
    {
        var action = FramesetStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case FramesetStartTagAction.Html:
                MergeHtml(token);
                return TokenDisposition.Done;
            case FramesetStartTagAction.Frameset:
                _site.InsertElement(token);
                return TokenDisposition.Done;
            case FramesetStartTagAction.Frame:
                _site.InsertVoidElement(token);
                return TokenDisposition.Done;
            case FramesetStartTagAction.Noframes:
                ProcessHeadContent(token);
                return TokenDisposition.Done;
            case FramesetStartTagAction.AnyOther:
                return TokenDisposition.Done;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagAfterFrameset(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Html)
        {
            MergeHtml(token);
        }
        else if (token.Tag is HtmlTag.Noframes)
        {
            ProcessHeadContent(token);
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagAfterBody(HtmlTag tag)
    {
        if (tag is not HtmlTag.Html)
        {
            _insertionMode = HtmlInsertionMode.InBody;
            return TokenDisposition.Reprocess;
        }

        if (!IsParsingFragment)
        {
            _insertionMode = HtmlInsertionMode.AfterAfterBody;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagInFrameset(HtmlTag tag)
    {
        if (tag is not HtmlTag.Frameset || _openElements.IsAtRoot || _openElements.HasTemplate())
        {
            return TokenDisposition.Done;
        }

        _openElements.Pop();
        if (!IsParsingFragment && _openElements.Current.Tag is not HtmlTag.Frameset)
        {
            _insertionMode = HtmlInsertionMode.AfterFrameset;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagAfterFrameset(HtmlTag tag)
    {
        if (tag is HtmlTag.Html)
        {
            _insertionMode = HtmlInsertionMode.AfterAfterFrameset;
        }

        return TokenDisposition.Done;
    }
}
