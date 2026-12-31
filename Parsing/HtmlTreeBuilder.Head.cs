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

// The modes before the body: Initial, BeforeHtml, BeforeHead, InHead, InHeadNoscript and AfterHead.
// The markup of a message often starts with its content, and then these modes insert the missing
// <html>, <head> and <body>.
internal sealed partial class HtmlTreeBuilder
{
    private static readonly TagActions<HeadStartTagAction> HeadStartTagActions = new TagActions<HeadStartTagAction>()
        .Add(HeadStartTagAction.Html, HtmlTag.Html)
        .Add(HeadStartTagAction.Void, HtmlTag.Base, HtmlTag.Basefont, HtmlTag.Bgsound, HtmlTag.Link, HtmlTag.Meta)
        .Add(HeadStartTagAction.Title, HtmlTag.Title)
        .Add(HeadStartTagAction.Noscript, HtmlTag.Noscript)
        .Add(HeadStartTagAction.RawText, HtmlTag.Noframes, HtmlTag.Style)
        .Add(HeadStartTagAction.Script, HtmlTag.Script)
        .Add(HeadStartTagAction.Template, HtmlTag.Template)
        .Add(HeadStartTagAction.Ignored, HtmlTag.Head);

    private static readonly TagActions<HeadNoscriptStartTagAction> HeadNoscriptStartTagActions = new TagActions<HeadNoscriptStartTagAction>()
        .Add(HeadNoscriptStartTagAction.Html, HtmlTag.Html)
        .Add(
            HeadNoscriptStartTagAction.HeadContent,
            HtmlTag.Basefont,
            HtmlTag.Bgsound,
            HtmlTag.Link,
            HtmlTag.Meta,
            HtmlTag.Noframes,
            HtmlTag.Style)
        .Add(HeadNoscriptStartTagAction.Ignored, HtmlTag.Head, HtmlTag.Noscript);

    private static readonly TagActions<AfterHeadStartTagAction> AfterHeadStartTagActions = new TagActions<AfterHeadStartTagAction>()
        .Add(AfterHeadStartTagAction.Html, HtmlTag.Html)
        .Add(AfterHeadStartTagAction.Body, HtmlTag.Body)
        .Add(AfterHeadStartTagAction.Frameset, HtmlTag.Frameset)
        .Add(
            AfterHeadStartTagAction.HeadContent,
            HtmlTag.Base,
            HtmlTag.Basefont,
            HtmlTag.Bgsound,
            HtmlTag.Link,
            HtmlTag.Meta,
            HtmlTag.Noframes,
            HtmlTag.Script,
            HtmlTag.Style,
            HtmlTag.Template,
            HtmlTag.Title)
        .Add(AfterHeadStartTagAction.Ignored, HtmlTag.Head);

    private enum HeadStartTagAction
    {
        AnyOther,
        Html,
        Void,
        Title,
        Noscript,
        RawText,
        Script,
        Template,
        Ignored,
    }

    private enum HeadNoscriptStartTagAction
    {
        AnyOther,
        Html,
        HeadContent,
        Ignored,
    }

    private enum AfterHeadStartTagAction
    {
        AnyOther,
        Html,
        Body,
        Frameset,
        HeadContent,
        Ignored,
    }

    // A document that lacks a doctype is in quirks mode.
    private void LeaveInitial()
    {
        _site.SetDefaultMode();
        _insertionMode = HtmlInsertionMode.BeforeHtml;
    }

    private void InsertMissingHtml()
    {
        var token = new HtmlTagToken(HtmlTag.Html);
        InsertHtml(token);
    }

    private void InsertMissingHead()
    {
        var token = new HtmlTagToken(HtmlTag.Head);
        InsertHead(token);
    }

    private void InsertMissingBody()
    {
        var token = new HtmlTagToken(HtmlTag.Body);
        InsertBody(token);

        // Unlike a <body> in the markup, this one can still be replaced by a <frameset>.
        _allowsFrameset = true;
    }

    private void LeaveHead()
    {
        _openElements.Pop();
        _insertionMode = HtmlInsertionMode.AfterHead;
    }

    private void LeaveHeadNoscript()
    {
        _openElements.Pop();
        _insertionMode = HtmlInsertionMode.InHead;
    }

    private void InsertHtml(in HtmlTagToken token)
    {
        _site.InsertHtml(token);
        _insertionMode = HtmlInsertionMode.BeforeHead;
    }

    private void InsertHead(in HtmlTagToken token)
    {
        _site.InsertHead(token);
        _insertionMode = HtmlInsertionMode.InHead;
    }

    private void InsertBody(in HtmlTagToken token)
    {
        _allowsFrameset = false;
        _site.InsertElement(token);
        _insertionMode = HtmlInsertionMode.InBody;
    }

    // An <html> tag that is not the first one.
    private void MergeHtml(in HtmlTagToken token)
    {
        if (!_openElements.HasTemplate())
        {
            _site.MergeAttributesIntoHtml(token.Attributes);
        }
    }

    // Inserts an element whose content is text up to the end tag.
    private void InsertTextElement(in HtmlTagToken token, HtmlTokenizerState state)
    {
        _tokenizer.State = state;
        _originalInsertionMode = _insertionMode;
        _insertionMode = HtmlInsertionMode.Text;
        _site.InsertElement(token);
    }

    private void LeaveText()
    {
        _openElements.Pop();
        _insertionMode = _originalInsertionMode;
    }

    private TokenDisposition ProcessStartTagBeforeHtml(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Html)
        {
            InsertHtml(token);
            return TokenDisposition.Done;
        }

        InsertMissingHtml();
        return TokenDisposition.Reprocess;
    }

    private TokenDisposition ProcessStartTagBeforeHead(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Html)
        {
            MergeHtml(token);
            return TokenDisposition.Done;
        }

        if (token.Tag is HtmlTag.Head)
        {
            InsertHead(token);
            return TokenDisposition.Done;
        }

        InsertMissingHead();
        return TokenDisposition.Reprocess;
    }

    private TokenDisposition ProcessStartTagInHead(in HtmlTagToken token)
    {
        if (ProcessHeadContent(token))
        {
            return TokenDisposition.Done;
        }

        LeaveHead();
        return TokenDisposition.Reprocess;
    }

    // Other modes use these rules too. The result is false for a tag that does not belong into the
    // head.
    private bool ProcessHeadContent(in HtmlTagToken token)
    {
        var action = HeadStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case HeadStartTagAction.Html:
                MergeHtml(token);
                return true;
            case HeadStartTagAction.Void:
                _site.InsertVoidElement(token);
                return true;
            case HeadStartTagAction.Title:
                InsertTextElement(token, HtmlTokenizerState.RcData);
                return true;
            case HeadStartTagAction.Noscript when _options.IsScriptingEnabled:
                InsertTextElement(token, HtmlTokenizerState.RawText);
                return true;
            case HeadStartTagAction.Noscript:
                _site.InsertElement(token);
                _insertionMode = HtmlInsertionMode.InHeadNoscript;
                return true;
            case HeadStartTagAction.RawText:
                InsertTextElement(token, HtmlTokenizerState.RawText);
                return true;
            case HeadStartTagAction.Script:
                InsertTextElement(token, HtmlTokenizerState.ScriptData);
                return true;
            case HeadStartTagAction.Template:
                InsertTemplate(token);
                return true;
            case HeadStartTagAction.Ignored:
                return true;
            case HeadStartTagAction.AnyOther:
                return false;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagInHeadNoscript(in HtmlTagToken token)
    {
        var action = HeadNoscriptStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case HeadNoscriptStartTagAction.Html:
                MergeHtml(token);
                return TokenDisposition.Done;
            case HeadNoscriptStartTagAction.HeadContent:
                ProcessHeadContent(token);
                return TokenDisposition.Done;
            case HeadNoscriptStartTagAction.Ignored:
                return TokenDisposition.Done;
            case HeadNoscriptStartTagAction.AnyOther:
                LeaveHeadNoscript();
                return TokenDisposition.Reprocess;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessStartTagAfterHead(in HtmlTagToken token)
    {
        var action = AfterHeadStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case AfterHeadStartTagAction.Html:
                MergeHtml(token);
                return TokenDisposition.Done;
            case AfterHeadStartTagAction.Body:
                InsertBody(token);
                return TokenDisposition.Done;
            case AfterHeadStartTagAction.Frameset:
                InsertFrameset(token);
                return TokenDisposition.Done;
            case AfterHeadStartTagAction.HeadContent:
                InsertIntoClosedHead(token);
                return TokenDisposition.Done;
            case AfterHeadStartTagAction.Ignored:
                return TokenDisposition.Done;
            case AfterHeadStartTagAction.AnyOther:
                InsertMissingBody();
                return TokenDisposition.Reprocess;
            default:
                throw new UnreachableException();
        }
    }

    // A <style> or <meta> between head and body still goes into the head.
    private void InsertIntoClosedHead(in HtmlTagToken token)
    {
        // This mode follows the head, so there is one.
        var head = _site.Head!;
        _openElements.Push(head);
        ProcessHeadContent(token);
        _openElements.Remove(head);
    }

    private TokenDisposition ProcessEndTagBeforeHtml(HtmlTag tag)
    {
        if (tag is HtmlTag.Head or HtmlTag.Body or HtmlTag.Html or HtmlTag.Br)
        {
            InsertMissingHtml();
            return TokenDisposition.Reprocess;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagBeforeHead(HtmlTag tag)
    {
        if (tag is HtmlTag.Head or HtmlTag.Body or HtmlTag.Html or HtmlTag.Br)
        {
            InsertMissingHead();
            return TokenDisposition.Reprocess;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagInHead(HtmlTag tag)
    {
        if (tag is HtmlTag.Template)
        {
            CloseTemplate();
        }
        else if (tag is HtmlTag.Head)
        {
            LeaveHead();
        }
        else if (tag is HtmlTag.Body or HtmlTag.Html or HtmlTag.Br)
        {
            LeaveHead();
            return TokenDisposition.Reprocess;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagInHeadNoscript(HtmlTag tag)
    {
        if (tag is HtmlTag.Noscript)
        {
            LeaveHeadNoscript();
        }
        else if (tag is HtmlTag.Br)
        {
            LeaveHeadNoscript();
            return TokenDisposition.Reprocess;
        }

        return TokenDisposition.Done;
    }

    private TokenDisposition ProcessEndTagAfterHead(HtmlTag tag)
    {
        if (tag is HtmlTag.Body or HtmlTag.Html or HtmlTag.Br)
        {
            InsertMissingBody();
            return TokenDisposition.Reprocess;
        }

        return TokenDisposition.Done;
    }
}
