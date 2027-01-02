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

using System.Collections.Generic;
using System.Diagnostics;
using HyperText.Dom;
using HyperText.Dom.CustomElements;
using HyperText.Dom.Elements;

namespace HyperText.Parsing;

// Builds the tree from the tokens. This file holds the state, the dispatch by insertion mode, and
// all tokens other than tags and text. The other parts of the class hold the modes.
//
// Blink moves on to the next mode by falling through a switch or by calling itself. Here, a mode
// returns Reprocess, and a loop dispatches the token again, so the depth of the stack does not
// depend on the markup.
internal sealed partial class HtmlTreeBuilder
{
    private readonly HtmlParserOptions _options;
    private readonly Document _document;
    private readonly HtmlTagTokenFactory _tagTokens;
    private readonly HtmlConstructionSite _site;
    private readonly OpenElementStack _openElements;
    private readonly ActiveFormattingElements _activeFormattingElements;

    // The element whose content a fragment will be. It is null for a document.
    private readonly Element? _contextElement;

    private readonly ElementTraits _contextTraits;

    // One mode for each open template, because the content of a template can be anything, such as
    // table rows.
    private readonly List<HtmlInsertionMode> _templateInsertionModes = [];

    // The text that the mode InTableText collects.
    private readonly CharacterBuffer _pendingTableText = new();

    private HtmlTokenizer _tokenizer;

    private HtmlInsertionMode _insertionMode = HtmlInsertionMode.Initial;

    // The mode at the start of a fragment, which depends on the context element
    private readonly HtmlInsertionMode _firstInsertionMode;

    // The mode to return to after Text or InTableText.
    private HtmlInsertionMode _originalInsertionMode = HtmlInsertionMode.Initial;

    // Whether a <frameset> can still replace the body. Any visible content rules it out.
    private bool _allowsFrameset = true;

    // The line break directly after <pre> or <textarea> does not count.
    private bool _skipsLeadingLineBreak;

    public int NodeCount => _site.NodeCount;

    public int OpenElementCount => _openElements.Count;

    // Whether nothing in a fragment is open, so that its next part does not depend on the previous
    // ones.
    public bool IsAtRoot => _openElements.IsAtRoot && _activeFormattingElements.Count == 0 && _insertionMode == _firstInsertionMode;

    // The newest element of the tree, or null if the last one did not get into the tree
    public Element? LastElement => _site.LastElement is { Parent: not null } element
        ? element
        : null;

    // The innermost element that is open. At the root of a fragment, this is null.
    public Element? CurrentElement => _openElements.Count == 0
        ? null
        : _openElements.Current.Node as Element;

    private bool IsParsingFragment => _contextElement is not null;

    // The standard calls this the adjusted current node: at the root of a fragment, the context
    // element counts.
    private ElementTraits AdjustedCurrentTraits
    {
        get
        {
            // Before <html>, the rules are those of HTML.
            if (_openElements.Count == 0)
            {
                return ElementTraits.Html;
            }

            return IsParsingFragment && _openElements.IsAtRoot
                ? _contextTraits
                : _openElements.Current.Traits;
        }
    }

    public HtmlTreeBuilder(HtmlTokenizer tokenizer, HtmlParserOptions options, Document document)
    {
        _tokenizer = tokenizer;
        _options = options;
        _document = document;
        _tagTokens = new HtmlTagTokenFactory(document);
        _site = new HtmlConstructionSite(document, options);
        _openElements = _site.OpenElements;
        _activeFormattingElements = _site.ActiveFormattingElements;
    }

    public HtmlTreeBuilder(HtmlTokenizer tokenizer, HtmlParserOptions options, DocumentFragment fragment, Element contextElement, RegistryAssignment registry)
    {
        _tokenizer = tokenizer;
        _options = options;
        _document = fragment.Document;
        _tagTokens = new HtmlTagTokenFactory(_document);
        _site = new HtmlConstructionSite(fragment, FindForm(contextElement), registry, options);
        _openElements = _site.OpenElements;
        _activeFormattingElements = _site.ActiveFormattingElements;
        _contextElement = contextElement;
        _contextTraits = ElementTraitTable.GetTraits(contextElement);
        if (contextElement.Tag is HtmlTag.Template)
        {
            _templateInsertionModes.Add(HtmlInsertionMode.InTemplateContents);
        }

        ResetInsertionMode();
        _firstInsertionMode = _insertionMode;
        _tokenizer.State = GetInitialState(contextElement);
        UpdateTokenizer();
    }

    public void ProcessToken(HtmlToken token)
    {
        switch (token.Kind)
        {
            case HtmlTokenKind.Text:
                ProcessText(token.Data);
                break;
            case HtmlTokenKind.StartTag:
                FinishText();
                ProcessStartTag(token);
                break;
            case HtmlTokenKind.EndTag:
                FinishText();
                ProcessEndTag(token);
                break;
            case HtmlTokenKind.Comment:
                FinishText();
                ProcessLeaf(_site.CreateComment(token));
                break;
            case HtmlTokenKind.ProcessingInstruction:
                FinishText();
                ProcessLeaf(_site.CreateProcessingInstruction(token));
                break;
            case HtmlTokenKind.Doctype:
                FinishText();
                ProcessDoctype(token);
                break;
            case HtmlTokenKind.EndOfFile:
                Finish();
                break;
            default:
                throw new UnreachableException();
        }

        UpdateTokenizer();
    }

    // Continues with another text, as if it followed the previous one. The state is that of the
    // previous tokenizer directly before its end.
    public void Continue(HtmlTokenizer tokenizer, HtmlTokenizerState state)
    {
        _tokenizer = tokenizer;
        if (state is not HtmlTokenizerState.Data)
        {
            // The markup does not contain a start tag for the context element of a fragment.
            tokenizer.ContinueElement(state, CurrentElement?.Name.LocalName ?? "");
        }

        UpdateTokenizer();
    }

    // Closes everything that is still open. After an early stop, this makes the tree valid.
    public void Finish()
    {
        FinishText();
        var disposition = TokenDisposition.Reprocess;
        while (disposition is TokenDisposition.Reprocess)
        {
            disposition = ProcessEndOfFileInMode();
        }

        _site.Finish();
        _openElements.PopAll();
    }

    // The last step, after the end of the file. The result is false if the copies would exceed the
    // node limit.
    public bool CopySelectedOptions(int maximumNodeCount)
    {
        var copier = new SelectedContentCopier(_document, maximumNodeCount - _site.NodeCount);
        return copier.Copy(_site.SelectedContents);
    }

    private void FinishText()
    {
        _site.FlushPendingText();
        _skipsLeadingLineBreak = false;
    }

    // How the tokenizer reads NULs and CDATA sections depends on the tree.
    private void UpdateTokenizer()
    {
        var traits = AdjustedCurrentTraits;
        var isForeignContent = (traits & (ElementTraits.Html | ElementTraits.MathMlTextIntegrationPoint | ElementTraits.HtmlIntegrationPoint)) is ElementTraits.None;
        _tokenizer.ReplaceNulls = isForeignContent || _insertionMode is HtmlInsertionMode.Text;
        _tokenizer.AllowCData = (traits & ElementTraits.Html) is ElementTraits.None;
    }

    private void ProcessStartTag(HtmlToken token)
    {
        var tag = _tagTokens.Create(token);
        if (IsForeignStartTag(tag.Name))
        {
            ProcessForeignStartTag(tag);
        }
        else
        {
            ProcessHtmlStartTag(tag);
        }
    }

    private void ProcessHtmlStartTag(in HtmlTagToken token)
    {
        var disposition = TokenDisposition.Reprocess;
        while (disposition is TokenDisposition.Reprocess)
        {
            disposition = ProcessStartTagInMode(token);
        }
    }

    private void ProcessEndTag(HtmlToken token)
    {
        var name = _document.GetElementName(MarkupNamespace.Html, token.Name);
        if ((AdjustedCurrentTraits & ElementTraits.Html) is ElementTraits.None)
        {
            ProcessForeignEndTag(name);
        }
        else
        {
            ProcessHtmlEndTag(name);
        }
    }

    private void ProcessHtmlEndTag(ElementName name)
    {
        var disposition = TokenDisposition.Reprocess;
        while (disposition is TokenDisposition.Reprocess)
        {
            disposition = ProcessEndTagInMode(name);
        }
    }

    private TokenDisposition ProcessStartTagInMode(in HtmlTagToken token)
    {
        switch (_insertionMode)
        {
            case HtmlInsertionMode.Initial:
                LeaveInitial();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.BeforeHtml:
                return ProcessStartTagBeforeHtml(token);
            case HtmlInsertionMode.BeforeHead:
                return ProcessStartTagBeforeHead(token);
            case HtmlInsertionMode.InHead:
                return ProcessStartTagInHead(token);
            case HtmlInsertionMode.InHeadNoscript:
                return ProcessStartTagInHeadNoscript(token);
            case HtmlInsertionMode.AfterHead:
                return ProcessStartTagAfterHead(token);
            case HtmlInsertionMode.InTemplateContents:
                return ProcessStartTagInTemplateContents(token);
            case HtmlInsertionMode.InBody:
                return ProcessStartTagInBody(token);
            case HtmlInsertionMode.Text:
                // The tokenizer does not report start tags in such content.
                throw new UnreachableException();
            case HtmlInsertionMode.InTable:
                return ProcessStartTagInTable(token);
            case HtmlInsertionMode.InTableText:
                FinishTableText();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InCaption:
                return ProcessStartTagInCaption(token);
            case HtmlInsertionMode.InColumnGroup:
                return ProcessStartTagInColumnGroup(token);
            case HtmlInsertionMode.InTableBody:
                return ProcessStartTagInTableBody(token);
            case HtmlInsertionMode.InRow:
                return ProcessStartTagInRow(token);
            case HtmlInsertionMode.InCell:
                return ProcessStartTagInCell(token);
            case HtmlInsertionMode.AfterBody:
            case HtmlInsertionMode.AfterAfterBody:
                return ProcessStartTagAfterBody(token);
            case HtmlInsertionMode.InFrameset:
                return ProcessStartTagInFrameset(token);
            case HtmlInsertionMode.AfterFrameset:
            case HtmlInsertionMode.AfterAfterFrameset:
                return ProcessStartTagAfterFrameset(token);
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndTagInMode(ElementName name)
    {
        switch (_insertionMode)
        {
            case HtmlInsertionMode.Initial:
                LeaveInitial();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.BeforeHtml:
                return ProcessEndTagBeforeHtml(name.Tag);
            case HtmlInsertionMode.BeforeHead:
                return ProcessEndTagBeforeHead(name.Tag);
            case HtmlInsertionMode.InHead:
                return ProcessEndTagInHead(name.Tag);
            case HtmlInsertionMode.InHeadNoscript:
                return ProcessEndTagInHeadNoscript(name.Tag);
            case HtmlInsertionMode.AfterHead:
                return ProcessEndTagAfterHead(name.Tag);
            case HtmlInsertionMode.InTemplateContents:
                return ProcessEndTagInTemplateContents(name.Tag);
            case HtmlInsertionMode.InBody:
                return ProcessEndTagInBody(name);
            case HtmlInsertionMode.Text:
                LeaveText();
                return TokenDisposition.Done;
            case HtmlInsertionMode.InTable:
                return ProcessEndTagInTable(name);
            case HtmlInsertionMode.InTableText:
                FinishTableText();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InCaption:
                return ProcessEndTagInCaption(name);
            case HtmlInsertionMode.InColumnGroup:
                return ProcessEndTagInColumnGroup(name.Tag);
            case HtmlInsertionMode.InTableBody:
                return ProcessEndTagInTableBody(name);
            case HtmlInsertionMode.InRow:
                return ProcessEndTagInRow(name);
            case HtmlInsertionMode.InCell:
                return ProcessEndTagInCell(name);
            case HtmlInsertionMode.AfterBody:
                return ProcessEndTagAfterBody(name.Tag);
            case HtmlInsertionMode.InFrameset:
                return ProcessEndTagInFrameset(name.Tag);
            case HtmlInsertionMode.AfterFrameset:
                return ProcessEndTagAfterFrameset(name.Tag);
            case HtmlInsertionMode.AfterAfterBody:
                _insertionMode = HtmlInsertionMode.InBody;
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.AfterAfterFrameset:
                return TokenDisposition.Done;
            default:
                throw new UnreachableException();
        }
    }

    private TokenDisposition ProcessEndOfFileInMode()
    {
        switch (_insertionMode)
        {
            case HtmlInsertionMode.Initial:
                LeaveInitial();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.BeforeHtml:
                InsertMissingHtml();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.BeforeHead:
                InsertMissingHead();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InHead:
                LeaveHead();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InHeadNoscript:
                LeaveHeadNoscript();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.AfterHead:
                InsertMissingBody();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.Text:
                LeaveText();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InTableText:
                FinishTableText();
                return TokenDisposition.Reprocess;
            case HtmlInsertionMode.InColumnGroup:
                CloseColumnGroup();
                return CloseTemplateAtEndOfFile();
            case HtmlInsertionMode.InTemplateContents:
            case HtmlInsertionMode.InBody:
            case HtmlInsertionMode.InTable:
            case HtmlInsertionMode.InCaption:
            case HtmlInsertionMode.InTableBody:
            case HtmlInsertionMode.InRow:
            case HtmlInsertionMode.InCell:
            case HtmlInsertionMode.InFrameset:
                return CloseTemplateAtEndOfFile();
            case HtmlInsertionMode.AfterBody:
            case HtmlInsertionMode.AfterFrameset:
            case HtmlInsertionMode.AfterAfterBody:
            case HtmlInsertionMode.AfterAfterFrameset:
                return TokenDisposition.Done;
            default:
                throw new UnreachableException();
        }
    }

    // Comments and processing instructions are kept everywhere. Outside the body, they go to the
    // document itself.
    private void ProcessLeaf(Node node)
    {
        if (_insertionMode is HtmlInsertionMode.InTableText)
        {
            FinishTableText();
        }

        var isForeign = (AdjustedCurrentTraits & ElementTraits.Html) is ElementTraits.None;
        if (isForeign)
        {
            _site.InsertIntoCurrent(node);
        }
        else if (_insertionMode is HtmlInsertionMode.Initial or HtmlInsertionMode.BeforeHtml or HtmlInsertionMode.AfterAfterBody or HtmlInsertionMode.AfterAfterFrameset)
        {
            _site.InsertIntoDocument(node);
        }
        else if (_insertionMode is HtmlInsertionMode.AfterBody)
        {
            _site.InsertIntoRoot(node);
        }
        else
        {
            _site.InsertIntoCurrent(node);
        }
    }

    // Only a doctype at the start counts.
    private void ProcessDoctype(HtmlToken token)
    {
        if (_insertionMode is HtmlInsertionMode.InTableText)
        {
            FinishTableText();
        }

        if (_insertionMode is HtmlInsertionMode.Initial)
        {
            _site.InsertDoctype(token);
            _insertionMode = HtmlInsertionMode.BeforeHtml;
        }
    }

    // Selects the mode that fits the open elements, after an element was closed that had a mode of
    // its own.
    private void ResetInsertionMode()
    {
        for (var i = _openElements.Count - 1; i > 0; i--)
        {
            if (FindInsertionMode(_openElements[i].Tag, false, out var mode))
            {
                _insertionMode = mode;
                return;
            }
        }

        var rootTag = _contextElement?.Tag ?? _openElements[0].Tag;
        _insertionMode = FindInsertionMode(rootTag, true, out var rootMode)
            ? rootMode
            : HtmlInsertionMode.InBody;
    }

    private bool FindInsertionMode(HtmlTag tag, bool isRoot, out HtmlInsertionMode mode)
    {
        mode = HtmlInsertionMode.InBody;
        if (tag is HtmlTag.Td or HtmlTag.Th && !isRoot)
        {
            mode = HtmlInsertionMode.InCell;
        }
        else if (tag is HtmlTag.Tr)
        {
            mode = HtmlInsertionMode.InRow;
        }
        else if (tag is HtmlTag.Tbody or HtmlTag.Thead or HtmlTag.Tfoot)
        {
            mode = HtmlInsertionMode.InTableBody;
        }
        else if (tag is HtmlTag.Caption)
        {
            mode = HtmlInsertionMode.InCaption;
        }
        else if (tag is HtmlTag.Colgroup)
        {
            mode = HtmlInsertionMode.InColumnGroup;
        }
        else if (tag is HtmlTag.Table)
        {
            mode = HtmlInsertionMode.InTable;
        }
        else if (tag is HtmlTag.Template)
        {
            mode = _templateInsertionModes[^1];
        }
        else if (tag is HtmlTag.Head && !isRoot)
        {
            mode = HtmlInsertionMode.InHead;
        }
        else if (tag is HtmlTag.Frameset)
        {
            mode = HtmlInsertionMode.InFrameset;
        }
        else if (tag is HtmlTag.Html)
        {
            mode = _site.Head is null
                ? HtmlInsertionMode.BeforeHead
                : HtmlInsertionMode.AfterHead;
        }
        else if (tag is not HtmlTag.Body)
        {
            return false;
        }

        return true;
    }

    // A context element inside a template is not related to a form outside it.
    private static FormElement? FindForm(Element contextElement)
    {
        FormElement? form = null;
        ContainerNode? current = contextElement;
        while (current is not null)
        {
            if (current is DocumentFragment { Host: not null })
            {
                return null;
            }

            form ??= current as FormElement;

            current = current.Parent;
        }

        return form;
    }

    // The content of these elements is text, so a fragment for one of them is text too.
    private HtmlTokenizerState GetInitialState(Element contextElement)
    {
        if (contextElement.Tag is HtmlTag.Noscript && _options.IsScriptingEnabled)
        {
            return HtmlTokenizerState.PlainText;
        }

        if (contextElement.Tag is HtmlTag.Title or HtmlTag.Textarea)
        {
            return HtmlTokenizerState.RcData;
        }

        return contextElement.Tag is HtmlTag.Style or HtmlTag.Xmp or HtmlTag.Iframe or HtmlTag.Noembed or HtmlTag.Noframes or HtmlTag.Script or HtmlTag.Plaintext
            ? HtmlTokenizerState.PlainText
            : HtmlTokenizerState.Data;
    }
}
