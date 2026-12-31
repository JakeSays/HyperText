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

// The start tags of the mode InBody. Captions, table cells and misplaced table content follow these
// rules too.
internal sealed partial class HtmlTreeBuilder
{
    private static readonly TagActions<BodyStartTagAction> BodyStartTagActions = new TagActions<BodyStartTagAction>()
        .Add(BodyStartTagAction.Html, HtmlTag.Html)
        .Add(
            BodyStartTagAction.HeadContent,
            HtmlTag.Base,
            HtmlTag.Basefont,
            HtmlTag.Bgsound,
            HtmlTag.Link,
            HtmlTag.Meta,
            HtmlTag.Noframes,
            HtmlTag.Script,
            HtmlTag.Style,
            HtmlTag.Title,
            HtmlTag.Template)
        .Add(BodyStartTagAction.Body, HtmlTag.Body)
        .Add(BodyStartTagAction.Frameset, HtmlTag.Frameset)
        .Add(
            BodyStartTagAction.Block,
            HtmlTag.Address,
            HtmlTag.Article,
            HtmlTag.Aside,
            HtmlTag.Blockquote,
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
            HtmlTag.Main,
            HtmlTag.Menu,
            HtmlTag.Nav,
            HtmlTag.Ol,
            HtmlTag.P,
            HtmlTag.Search,
            HtmlTag.Section,
            HtmlTag.Summary,
            HtmlTag.Ul)
        .Add(BodyStartTagAction.ListItem, HtmlTag.Li)
        .Add(BodyStartTagAction.DescriptionItem, HtmlTag.Dd, HtmlTag.Dt)
        .Add(BodyStartTagAction.Input, HtmlTag.Input)
        .Add(BodyStartTagAction.Button, HtmlTag.Button)
        .Add(BodyStartTagAction.Heading, HtmlTag.H1, HtmlTag.H2, HtmlTag.H3, HtmlTag.H4, HtmlTag.H5, HtmlTag.H6)
        .Add(BodyStartTagAction.Preformatted, HtmlTag.Listing, HtmlTag.Pre)
        .Add(BodyStartTagAction.Form, HtmlTag.Form)
        .Add(BodyStartTagAction.Plaintext, HtmlTag.Plaintext)
        .Add(BodyStartTagAction.Anchor, HtmlTag.A)
        .Add(
            BodyStartTagAction.Formatting,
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
        .Add(BodyStartTagAction.NoBreak, HtmlTag.Nobr)
        .Add(BodyStartTagAction.ObjectOrMarquee, HtmlTag.Applet, HtmlTag.Object, HtmlTag.Marquee)
        .Add(BodyStartTagAction.Table, HtmlTag.Table)
        .Add(BodyStartTagAction.Image, HtmlTag.Image)
        .Add(
            BodyStartTagAction.VisibleVoid,
            HtmlTag.Area,
            HtmlTag.Br,
            HtmlTag.Embed,
            HtmlTag.Img,
            HtmlTag.Keygen,
            HtmlTag.Wbr)
        .Add(BodyStartTagAction.InvisibleVoid, HtmlTag.Param, HtmlTag.Source, HtmlTag.Track)
        .Add(BodyStartTagAction.Rule, HtmlTag.Hr)
        .Add(BodyStartTagAction.TextArea, HtmlTag.Textarea)
        .Add(BodyStartTagAction.Example, HtmlTag.Xmp)
        .Add(BodyStartTagAction.InlineFrame, HtmlTag.Iframe)
        .Add(BodyStartTagAction.Noembed, HtmlTag.Noembed)
        .Add(BodyStartTagAction.Noscript, HtmlTag.Noscript)
        .Add(BodyStartTagAction.Select, HtmlTag.Select)
        .Add(BodyStartTagAction.OptionGroup, HtmlTag.Optgroup)
        .Add(BodyStartTagAction.Option, HtmlTag.Option)
        .Add(BodyStartTagAction.RubyBase, HtmlTag.Rb, HtmlTag.Rtc)
        .Add(BodyStartTagAction.RubyText, HtmlTag.Rp, HtmlTag.Rt)
        .Add(
            BodyStartTagAction.Ignored,
            HtmlTag.Caption,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Frame,
            HtmlTag.Head,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead,
            HtmlTag.Th,
            HtmlTag.Td,
            HtmlTag.Tr);

    private enum BodyStartTagAction
    {
        AnyOther,
        Html,
        HeadContent,
        Body,
        Frameset,
        Block,
        ListItem,
        DescriptionItem,
        Input,
        Button,
        Heading,
        Preformatted,
        Form,
        Plaintext,
        Anchor,
        Formatting,
        NoBreak,
        ObjectOrMarquee,
        Table,
        Image,
        VisibleVoid,
        InvisibleVoid,
        Rule,
        TextArea,
        Example,
        InlineFrame,
        Noembed,
        Noscript,
        Select,
        OptionGroup,
        Option,
        RubyBase,
        RubyText,
        Ignored,
    }

    private TokenDisposition ProcessStartTagInBody(in HtmlTagToken token)
    {
        var action = BodyStartTagActions.GetAction(token.Tag);
        switch (action)
        {
            case BodyStartTagAction.Html:
                MergeHtml(token);
                break;
            case BodyStartTagAction.HeadContent:
                ProcessHeadContent(token);
                break;
            case BodyStartTagAction.Body:
                MergeBody(token);
                break;
            case BodyStartTagAction.Frameset:
                ReplaceBodyWithFrameset(token);
                break;
            case BodyStartTagAction.Block:
                CloseParagraph();
                _site.InsertElement(token);
                break;
            case BodyStartTagAction.ListItem:
                CloseItem(HtmlTag.Li, HtmlTag.Li);
                CloseParagraph();
                _site.InsertElement(token);
                break;
            case BodyStartTagAction.DescriptionItem:
                CloseItem(HtmlTag.Dd, HtmlTag.Dt);
                CloseParagraph();
                _site.InsertElement(token);
                break;
            case BodyStartTagAction.Input:
                InsertInput(token);
                break;
            case BodyStartTagAction.Button:
                if (_openElements.IsInScope(HtmlTag.Button))
                {
                    _openElements.PopUntilPopped(HtmlTag.Button);
                    return TokenDisposition.Reprocess;
                }

                InsertVisible(token);
                break;
            case BodyStartTagAction.Heading:
                CloseParagraph();
                if (_openElements.Current.Has(ElementTraits.Heading))
                {
                    _openElements.Pop();
                }

                _site.InsertElement(token);
                break;
            case BodyStartTagAction.Preformatted:
                CloseParagraph();
                _site.InsertElement(token);
                _skipsLeadingLineBreak = true;
                _allowsFrameset = false;
                break;
            case BodyStartTagAction.Form:
                InsertForm(token);
                break;
            case BodyStartTagAction.Plaintext:
                CloseParagraph();
                _site.InsertElement(token);
                _tokenizer.State = HtmlTokenizerState.PlainText;
                break;
            case BodyStartTagAction.Anchor:
                CloseAnchor(token.Name);
                _site.ReconstructActiveFormattingElements();
                _site.InsertFormattingElement(token);
                break;
            case BodyStartTagAction.Formatting:
                _site.ReconstructActiveFormattingElements();
                _site.InsertFormattingElement(token);
                break;
            case BodyStartTagAction.NoBreak:
                InsertNoBreak(token);
                break;
            case BodyStartTagAction.ObjectOrMarquee:
                InsertVisible(token);
                _activeFormattingElements.AddMarker();
                break;
            case BodyStartTagAction.Table:
                InsertTable(token);
                break;
            case BodyStartTagAction.Image:
                // Many pages have used this tag by mistake, so it means the same as <img>.
                var image = new HtmlTagToken(HtmlElementNames.Img, token.Attributes, token.IsSelfClosing);
                InsertVisibleVoid(image);
                break;
            case BodyStartTagAction.VisibleVoid:
                InsertVisibleVoid(token);
                break;
            case BodyStartTagAction.InvisibleVoid:
                _site.InsertVoidElement(token);
                break;
            case BodyStartTagAction.Rule:
                InsertRule(token);
                break;
            case BodyStartTagAction.TextArea:
                InsertTextElement(token, HtmlTokenizerState.RcData);
                _skipsLeadingLineBreak = true;
                _allowsFrameset = false;
                break;
            case BodyStartTagAction.Example:
                CloseParagraph();
                _site.ReconstructActiveFormattingElements();
                _allowsFrameset = false;
                InsertTextElement(token, HtmlTokenizerState.RawText);
                break;
            case BodyStartTagAction.InlineFrame:
                _allowsFrameset = false;
                InsertTextElement(token, HtmlTokenizerState.RawText);
                break;
            case BodyStartTagAction.Noembed:
                InsertTextElement(token, HtmlTokenizerState.RawText);
                break;
            case BodyStartTagAction.Noscript when _options.IsScriptingEnabled:
                InsertTextElement(token, HtmlTokenizerState.RawText);
                break;
            case BodyStartTagAction.Noscript:
                InsertOther(token);
                break;
            case BodyStartTagAction.Select:
                InsertSelect(token);
                break;
            case BodyStartTagAction.OptionGroup:
                InsertOptionGroup(token);
                break;
            case BodyStartTagAction.Option:
                InsertOption(token);
                break;
            case BodyStartTagAction.RubyBase:
                if (_openElements.IsInScope(HtmlTag.Ruby))
                {
                    _openElements.PopImplied();
                }

                _site.InsertElement(token);
                break;
            case BodyStartTagAction.RubyText:
                if (_openElements.IsInScope(HtmlTag.Ruby))
                {
                    _openElements.PopImpliedExcept(HtmlTag.Rtc);
                }

                _site.InsertElement(token);
                break;
            case BodyStartTagAction.Ignored:
                break;
            case BodyStartTagAction.AnyOther:
                InsertOther(token);
                break;
            default:
                throw new UnreachableException();
        }

        return TokenDisposition.Done;
    }

    // Many start tags end an open paragraph.
    private void CloseParagraph()
    {
        if (_openElements.HasParagraphInButtonScope)
        {
            _openElements.PopUntilPopped(HtmlTag.P);
        }
    }

    // A list item ends the one before it, unless a nested list or another special element is open
    // in between.
    private void CloseItem(HtmlTag tag, HtmlTag alternativeTag)
    {
        _allowsFrameset = false;
        for (var i = _openElements.Count - 1; i >= 0; i--)
        {
            ref readonly var entry = ref _openElements[i];
            if (entry.Tag == tag || entry.Tag == alternativeTag)
            {
                _openElements.PopUntilPopped(entry.Tag);
                return;
            }

            if (entry.Has(ElementTraits.Special) && entry.Tag is not (HtmlTag.Address or HtmlTag.Div or HtmlTag.P))
            {
                return;
            }
        }
    }

    // Links cannot be nested, so a new one ends the open one.
    private void CloseAnchor(ElementName name)
    {
        if (_activeFormattingElements.FindLast(name) is not { } anchor)
        {
            return;
        }

        RunAdoptionAgency(name);
        _activeFormattingElements.Remove(anchor);
        if (_openElements.Contains(anchor))
        {
            _openElements.Remove(anchor);
        }
    }

    // A second <body> tag only adds its attributes to the body.
    private void MergeBody(in HtmlTagToken token)
    {
        if (_openElements.Body is null || _openElements.IsAtRoot || _openElements.HasTemplate())
        {
            return;
        }

        _allowsFrameset = false;
        _site.MergeAttributesIntoBody(token.Attributes);
    }

    private void ReplaceBodyWithFrameset(in HtmlTagToken token)
    {
        if (_openElements.Body is not { } body || _openElements.IsAtRoot || !_allowsFrameset)
        {
            return;
        }

        body.Parent?.RemoveChildUnchecked(body);
        _openElements.PopUntil(body);
        _openElements.PopBody();
        InsertFrameset(token);
    }

    private void InsertVisible(in HtmlTagToken token)
    {
        _site.ReconstructActiveFormattingElements();
        _site.InsertElement(token);
        _allowsFrameset = false;
    }

    private void InsertVisibleVoid(in HtmlTagToken token)
    {
        _site.ReconstructActiveFormattingElements();
        _site.InsertVoidElement(token);
        _allowsFrameset = false;
    }

    private void InsertInput(in HtmlTagToken token)
    {
        if (_openElements.IsInScope(HtmlTag.Select))
        {
            _openElements.PopUntilPopped(HtmlTag.Select);
        }

        _site.ReconstructActiveFormattingElements();
        _site.InsertVoidElement(token);
        if (!IsHiddenInput(token))
        {
            _allowsFrameset = false;
        }
    }

    private void InsertForm(in HtmlTagToken token)
    {
        var isInTemplate = _openElements.HasTemplate();
        if (_site.Form is null || isInTemplate)
        {
            CloseParagraph();
            _site.InsertForm(token, isInTemplate);
        }
    }

    private void InsertNoBreak(in HtmlTagToken token)
    {
        _site.ReconstructActiveFormattingElements();
        if (_openElements.IsInScope(HtmlTag.Nobr))
        {
            RunAdoptionAgency(token.Name);
            _site.ReconstructActiveFormattingElements();
        }

        _site.InsertFormattingElement(token);
    }

    // In quirks mode, a table is part of the paragraph that it is in.
    private void InsertTable(in HtmlTagToken token)
    {
        if (_document.Mode is not DocumentMode.Quirks)
        {
            CloseParagraph();
        }

        _site.InsertElement(token);
        _allowsFrameset = false;
        _insertionMode = HtmlInsertionMode.InTable;
    }

    private void InsertRule(in HtmlTagToken token)
    {
        CloseParagraph();
        if (_openElements.IsInScope(HtmlTag.Select))
        {
            _openElements.PopImplied();
        }

        _site.InsertVoidElement(token);
        _allowsFrameset = false;
    }

    // A <select> inside of another one only ends it.
    private void InsertSelect(in HtmlTagToken token)
    {
        if (_contextElement?.Tag is HtmlTag.Select)
        {
            return;
        }

        if (_openElements.IsInScope(HtmlTag.Select))
        {
            _openElements.PopUntilPopped(HtmlTag.Select);
            return;
        }

        InsertVisible(token);
    }

    private void InsertOptionGroup(in HtmlTagToken token)
    {
        if (_openElements.IsInScope(HtmlTag.Select))
        {
            _openElements.PopImplied();
        }
        else if (_openElements.Current.Tag is HtmlTag.Option)
        {
            _openElements.Pop();
        }

        _site.ReconstructActiveFormattingElements();
        _site.InsertElement(token);
    }

    private void InsertOption(in HtmlTagToken token)
    {
        if (_openElements.IsInScope(HtmlTag.Select))
        {
            _openElements.PopImpliedExcept(HtmlTag.Optgroup);
        }
        else if (_openElements.Current.Tag is HtmlTag.Option)
        {
            _openElements.Pop();
        }

        _site.ReconstructActiveFormattingElements();
        _site.InsertElement(token);
    }

    private void InsertOther(in HtmlTagToken token)
    {
        _site.ReconstructActiveFormattingElements();
        if (token.Name.LocalName is "math")
        {
            InsertForeign(token, MathMlElementNames.Math);
        }
        else if (token.Name.LocalName is "svg")
        {
            InsertForeign(token, SvgElementNames.Svg);
        }
        else
        {
            _site.InsertElement(token);
        }
    }
}
