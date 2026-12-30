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
using System.Runtime.InteropServices;
using HyperText.Dom;

namespace HyperText.Parsing;

// Content of <svg> and <math>. The insertion modes do not apply there, except in a few elements that can contain
// HTML, such as the <foreignObject> of SVG.
internal sealed partial class HtmlTreeBuilder
{
    // The only MathML attribute with capital letters.
    private const string LowercaseDefinitionUrl = "definitionurl";
    private const string DefinitionUrl = "definitionURL";

    private ElementName AdjustedCurrentName
    {
        get
        {
            var element = _openElements.IsAtRoot
                ? _contextElement
                : _openElements.Current.Node as Element;
            return element?.Name ?? HtmlElementNames.GetElementName(HtmlTag.Html);
        }
    }

    // These tags show that the author forgot to close the <svg> or <math>, so they end it.
    private static bool EndsForeignContent(in HtmlTagToken token)
    {
        if (token.Tag is HtmlTag.Font)
        {
            var attributes = token.Attributes;
            return (attributes.GetValue(HtmlAttribute.Color) ?? attributes.GetValue(HtmlAttribute.Face) ?? attributes.GetValue(HtmlAttribute.Size)) is not null;
        }

        return token.Tag is HtmlTag.B
            or HtmlTag.Big
            or HtmlTag.Blockquote
            or HtmlTag.Body
            or HtmlTag.Br
            or HtmlTag.Center
            or HtmlTag.Code
            or HtmlTag.Dd
            or HtmlTag.Div
            or HtmlTag.Dl
            or HtmlTag.Dt
            or HtmlTag.Em
            or HtmlTag.Embed
            or HtmlTag.H1
            or HtmlTag.H2
            or HtmlTag.H3
            or HtmlTag.H4
            or HtmlTag.H5
            or HtmlTag.H6
            or HtmlTag.Head
            or HtmlTag.Hr
            or HtmlTag.I
            or HtmlTag.Img
            or HtmlTag.Li
            or HtmlTag.Listing
            or HtmlTag.Menu
            or HtmlTag.Meta
            or HtmlTag.Nobr
            or HtmlTag.Ol
            or HtmlTag.P
            or HtmlTag.Pre
            or HtmlTag.Ruby
            or HtmlTag.S
            or HtmlTag.Small
            or HtmlTag.Span
            or HtmlTag.Strong
            or HtmlTag.Strike
            or HtmlTag.Sub
            or HtmlTag.Sup
            or HtmlTag.Table
            or HtmlTag.Tt
            or HtmlTag.U
            or HtmlTag.Ul
            or HtmlTag.Var;
    }

    private bool IsForeignText()
    {
        return (AdjustedCurrentTraits & (ElementTraits.Html | ElementTraits.MathMlTextIntegrationPoint | ElementTraits.HtmlIntegrationPoint)) is ElementTraits.None;
    }

    private bool IsForeignStartTag(ElementName name)
    {
        var traits = AdjustedCurrentTraits;
        if ((traits & (ElementTraits.Html | ElementTraits.HtmlIntegrationPoint)) is not ElementTraits.None)
        {
            return false;
        }

        if ((traits & ElementTraits.MathMlTextIntegrationPoint) is not ElementTraits.None)
        {
            return name.LocalName is "mglyph" or "malignmark";
        }

        return name.LocalName is not "svg" || !IsAnnotation();
    }

    private bool IsAnnotation()
    {
        return AdjustedCurrentName.Equals(MathMlElementNames.AnnotationXml);
    }

    private void ProcessForeignStartTag(in HtmlTagToken token)
    {
        if (EndsForeignContent(token))
        {
            _openElements.PopToHtmlContent();
            ProcessHtmlStartTag(token);
            return;
        }

        InsertForeign(token, AdjustedCurrentName);
    }

    // The new element belongs to the namespace of the other name.
    private void InsertForeign(in HtmlTagToken token, ElementName otherName)
    {
        var localName = GetForeignTagName(token.Name.LocalName, otherName.Namespace);
        var name = _document.GetElementNameInNamespace(otherName, localName);
        var attributes = GetForeignAttributes(token.Attributes, otherName.Namespace);
        _site.InsertForeignElement(name, attributes, token.IsSelfClosing);
    }

    private void ProcessForeignEndTag(ElementName name)
    {
        if (name.Tag is HtmlTag.Br or HtmlTag.P)
        {
            _openElements.PopToHtmlContent();
            ProcessHtmlEndTag(name);
            return;
        }

        var localName = GetForeignTagName(name.LocalName, AdjustedCurrentName.Namespace);
        var index = _openElements.LastIndexInForeignContent(localName);
        if (index >= 0)
        {
            _openElements.PopUntilPopped((Element)_openElements[index].Node);
            return;
        }

        // Blink keeps the corrected name for the HTML rules, so "</foreignobject>" does not end an HTML element that
        // has this name.
        var htmlName = _document.GetElementName(MarkupNamespace.Html, localName);
        ProcessHtmlEndTag(htmlName);
    }

    private static string GetForeignTagName(string name, MarkupNamespace markupNamespace)
    {
        return markupNamespace is MarkupNamespace.Svg
            ? SvgElementCase.Find(name) ?? name
            : name;
    }

    // Restores the case of the attributes and puts those like "xlink:href" into their namespace.
    private AttributeSet GetForeignAttributes(AttributeSet attributes, MarkupNamespace markupNamespace)
    {
        if (attributes.Entries.IsEmpty)
        {
            return attributes;
        }

        var entries = new List<ElementAttribute>(attributes.Entries.Length);
        foreach (var entry in attributes.Entries)
        {
            var name = GetForeignAttributeName(entry.Name, markupNamespace);
            var attribute = new ElementAttribute(name, entry.Value);
            entries.Add(attribute);
        }

        return _document.GetSharedAttributes(CollectionsMarshal.AsSpan(entries));
    }

    private AttributeName GetForeignAttributeName(AttributeName name, MarkupNamespace markupNamespace)
    {
        if (ForeignAttributeNames.Find(name.LocalName) is { } foreignName)
        {
            return foreignName;
        }

        var correctedName = markupNamespace is MarkupNamespace.Svg
            ? SvgAttributeCase.Find(name.LocalName)
            : GetMathMlAttributeName(name.LocalName);
        return correctedName is null
            ? name
            : _document.GetAttributeName(correctedName);
    }

    private static string? GetMathMlAttributeName(string name)
    {
        return name is LowercaseDefinitionUrl
            ? DefinitionUrl
            : null;
    }
}
