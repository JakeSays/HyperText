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

// The end tags of the mode InBody. Captions, table cells and misplaced table content follow these
// rules too.
internal sealed partial class HtmlTreeBuilder
{
    private static readonly TagActions<BodyEndTagAction> BodyEndTagActions = new TagActions<BodyEndTagAction>()
        .Add(BodyEndTagAction.Body, HtmlTag.Body)
        .Add(BodyEndTagAction.Html, HtmlTag.Html)
        .Add(
            BodyEndTagAction.Block,
            HtmlTag.Address,
            HtmlTag.Article,
            HtmlTag.Aside,
            HtmlTag.Blockquote,
            HtmlTag.Button,
            HtmlTag.Center,
            HtmlTag.Details,
            HtmlTag.Dialog,
            HtmlTag.Dir,
            HtmlTag.Div,
            HtmlTag.Dl,
            HtmlTag.Fieldset,
            HtmlTag.Figcaption,
            HtmlTag.Figure,
            HtmlTag.Footer,
            HtmlTag.Header,
            HtmlTag.Hgroup,
            HtmlTag.Listing,
            HtmlTag.Main,
            HtmlTag.Menu,
            HtmlTag.Nav,
            HtmlTag.Ol,
            HtmlTag.Pre,
            HtmlTag.Search,
            HtmlTag.Section,
            HtmlTag.Summary,
            HtmlTag.Select,
            HtmlTag.Ul,
            HtmlTag.Dd,
            HtmlTag.Dt)
        .Add(BodyEndTagAction.Form, HtmlTag.Form)
        .Add(BodyEndTagAction.Paragraph, HtmlTag.P)
        .Add(BodyEndTagAction.ListItem, HtmlTag.Li)
        .Add(BodyEndTagAction.Heading, HtmlTag.H1, HtmlTag.H2, HtmlTag.H3, HtmlTag.H4, HtmlTag.H5, HtmlTag.H6)
        .Add(
            BodyEndTagAction.Formatting,
            HtmlTag.A,
            HtmlTag.Nobr,
            HtmlTag.B,
            HtmlTag.Big,
            HtmlTag.Code,
            HtmlTag.Em,
            HtmlTag.Font,
            HtmlTag.I,
            HtmlTag.S,
            HtmlTag.Small,
            HtmlTag.Strike,
            HtmlTag.Strong,
            HtmlTag.Tt,
            HtmlTag.U)
        .Add(BodyEndTagAction.ObjectOrMarquee, HtmlTag.Applet, HtmlTag.Object, HtmlTag.Marquee)
        .Add(BodyEndTagAction.LineBreak, HtmlTag.Br)
        .Add(BodyEndTagAction.Template, HtmlTag.Template);

    private enum BodyEndTagAction
    {
        AnyOther,
        Body,
        Html,
        Block,
        Form,
        Paragraph,
        ListItem,
        Heading,
        Formatting,
        ObjectOrMarquee,
        LineBreak,
        Template,
    }

    private TokenDisposition ProcessEndTagInBody(ElementName name)
    {
        var action = BodyEndTagActions.GetAction(name.Tag);
        switch (action)
        {
            case BodyEndTagAction.Body:
                LeaveBody();
                break;
            case BodyEndTagAction.Html:
                return LeaveBody()
                    ? TokenDisposition.Reprocess
                    : TokenDisposition.Done;
            case BodyEndTagAction.Block:
                if (_openElements.IsInScope(name.Tag))
                {
                    _openElements.PopUntilPopped(name.Tag);
                }

                break;
            case BodyEndTagAction.Form:
                CloseForm(name);
                break;
            case BodyEndTagAction.Paragraph:
                if (_openElements.HasParagraphInButtonScope)
                {
                    CloseParagraph();
                }
                else
                {
                    InsertEmptyParagraph();
                }

                break;
            case BodyEndTagAction.ListItem:
                if (_openElements.IsInListItemScope(HtmlTag.Li))
                {
                    _openElements.PopUntilPopped(HtmlTag.Li);
                }

                break;
            case BodyEndTagAction.Heading:
                // Any heading end tag closes any heading.
                if (_openElements.HasHeadingInScope())
                {
                    _openElements.PopUntilHeadingPopped();
                }

                break;
            case BodyEndTagAction.Formatting:
                RunAdoptionAgency(name);
                break;
            case BodyEndTagAction.ObjectOrMarquee:
                if (_openElements.IsInScope(name.Tag))
                {
                    _openElements.PopUntilPopped(name.Tag);
                    _activeFormattingElements.ClearToLastMarker();
                }

                break;
            case BodyEndTagAction.LineBreak:
                // Browsers have always treated </br> as <br>.
                InsertVisibleVoid(new HtmlTagToken(HtmlTag.Br));
                break;
            case BodyEndTagAction.Template:
                CloseTemplate();
                break;
            case BodyEndTagAction.AnyOther:
                CloseOther(name);
                break;
            default:
                throw new UnreachableException();
        }

        return TokenDisposition.Done;
    }

    // The body stays on the stack, because content that follows still goes into it.
    private bool LeaveBody()
    {
        if (!_openElements.IsInScope(HtmlTag.Body))
        {
            return false;
        }

        _insertionMode = HtmlInsertionMode.AfterBody;
        return true;
    }

    // Elements that were opened inside of the form stay open. After the form is closed, the rules
    // for any other end tag run too, as in Blink.
    private void CloseForm(ElementName name)
    {
        if (!_openElements.HasTemplate())
        {
            var form = _site.ClearFormPointer();
            if (form is null || !_openElements.IsInScope(form))
            {
                return;
            }

            _openElements.PopImplied();
            _openElements.Remove(form);
        }

        CloseOther(name);
    }

    // An end tag for a paragraph that is not open.
    private void InsertEmptyParagraph()
    {
        _site.InsertElement(new HtmlTagToken(HtmlTag.P));
        _openElements.Pop();
    }

    // Closes the nearest open element with this name, unless a special element is open inside of
    // it.
    private void CloseOther(ElementName name)
    {
        var index = _openElements.LastIndexInSpecial(name);
        if (index >= 0)
        {
            _openElements.PopUntilPopped((Element)_openElements[index].Node);
        }
    }
}
