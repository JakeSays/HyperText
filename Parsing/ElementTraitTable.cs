/*
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 * Copyright (C) 2011 Apple Inc. All rights reserved.
 * Copyright (C) 2012 Company 100, Inc. All rights reserved.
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
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing;

// Finds the traits of an element. Blink tests the names each time instead.
internal static class ElementTraitTable
{
    // The root of a fragment replaces <html>, so every search ends there.
    public const ElementTraits FragmentRoot = ElementTraits.Html | ElementTraits.Special | GeneralScopes | TableScopes;

    private const ElementTraits GeneralScopes = ElementTraits.ScopeBoundary | ElementTraits.ListItemScopeBoundary | ElementTraits.ButtonScopeBoundary;
    private const ElementTraits TableScopes = ElementTraits.TableScopeBoundary | ElementTraits.TableBodyScopeBoundary | ElementTraits.TableRowScopeBoundary;

    private const string EncodingAttribute = "encoding";

    private static readonly ElementTraits[] HtmlTraits = CreateHtmlTraits();

    public static ElementTraits GetTraits(Element element)
    {
        switch (element.Name.Namespace)
        {
            case MarkupNamespace.Html:
                return HtmlTraits[(int)element.Tag];
            case MarkupNamespace.Svg:
                return GetSvgTraits(GetPlainName(element));
            case MarkupNamespace.MathMl:
                return GetMathMlTraits(element, GetPlainName(element));
            case MarkupNamespace.None:
            case MarkupNamespace.XLink:
            case MarkupNamespace.Xml:
            case MarkupNamespace.Xmlns:
            case MarkupNamespace.Other:
                // Only code creates such elements. One of them can be the context of a fragment.
                return ElementTraits.None;
            default:
                throw new ArgumentOutOfRangeException(nameof(element), element, "The namespace is not defined.");
        }
    }

    // Each unprefixed name is a single object, so comparing references is enough after this.
    private static ElementName GetPlainName(Element element)
    {
        return element.Name.Prefix is null
            ? element.Name
            : ElementName.Create(element.Name.Namespace, element.Name.LocalName);
    }

    private static ElementTraits GetSvgTraits(ElementName name)
    {
        var isIntegrationPoint = name == SvgElementNames.ForeignObject || name == SvgElementNames.Desc || name == SvgElementNames.Title;
        return isIntegrationPoint
            ? ElementTraits.Special | GeneralScopes | ElementTraits.HtmlIntegrationPoint
            : ElementTraits.None;
    }

    private static ElementTraits GetMathMlTraits(Element element, ElementName name)
    {
        if (name == MathMlElementNames.Mi || name == MathMlElementNames.Mo || name == MathMlElementNames.Mn || name == MathMlElementNames.Ms || name == MathMlElementNames.Mtext)
        {
            return ElementTraits.Special | GeneralScopes | ElementTraits.MathMlTextIntegrationPoint;
        }

        if (name != MathMlElementNames.AnnotationXml)
        {
            return ElementTraits.None;
        }

        return HasHtmlEncoding(element)
            ? ElementTraits.Special | GeneralScopes | ElementTraits.HtmlIntegrationPoint
            : ElementTraits.Special | GeneralScopes;
    }

    private static bool HasHtmlEncoding(Element element)
    {
        var name = element.Document.GetAttributeName(EncodingAttribute);
        var encoding = element.GetAttribute(name);
        return encoding is not null && (Ascii.EqualsIgnoreCase(encoding, "text/html") || Ascii.EqualsIgnoreCase(encoding, "application/xhtml+xml"));
    }

    private static ElementTraits[] CreateHtmlTraits()
    {
        var traits = new ElementTraits[Enum.GetValues<HtmlTag>().Length];
        Array.Fill(traits, ElementTraits.Html);
        Add(
            traits,
            ElementTraits.Special,
            HtmlTag.Address,
            HtmlTag.Area,
            HtmlTag.Applet,
            HtmlTag.Article,
            HtmlTag.Aside,
            HtmlTag.Base,
            HtmlTag.Basefont,
            HtmlTag.Bgsound,
            HtmlTag.Blockquote,
            HtmlTag.Body,
            HtmlTag.Br,
            HtmlTag.Button,
            HtmlTag.Caption,
            HtmlTag.Center,
            HtmlTag.Col,
            HtmlTag.Colgroup,
            HtmlTag.Dd,
            HtmlTag.Details,
            HtmlTag.Dir,
            HtmlTag.Div,
            HtmlTag.Dl,
            HtmlTag.Dt,
            HtmlTag.Embed,
            HtmlTag.Fieldset,
            HtmlTag.Figcaption,
            HtmlTag.Figure,
            HtmlTag.Footer,
            HtmlTag.Form,
            HtmlTag.Frame,
            HtmlTag.Frameset,
            HtmlTag.H1,
            HtmlTag.H2,
            HtmlTag.H3,
            HtmlTag.H4,
            HtmlTag.H5,
            HtmlTag.H6,
            HtmlTag.Head,
            HtmlTag.Header,
            HtmlTag.Hgroup,
            HtmlTag.Hr,
            HtmlTag.Html,
            HtmlTag.Iframe,
            HtmlTag.Img,
            HtmlTag.Input,
            HtmlTag.Li,
            HtmlTag.Link,
            HtmlTag.Listing,
            HtmlTag.Main,
            HtmlTag.Marquee,
            HtmlTag.Menu,
            HtmlTag.Meta,
            HtmlTag.Nav,
            HtmlTag.Noembed,
            HtmlTag.Noframes,
            HtmlTag.Noscript,
            HtmlTag.Object,
            HtmlTag.Ol,
            HtmlTag.P,
            HtmlTag.Param,
            HtmlTag.Plaintext,
            HtmlTag.Pre,
            HtmlTag.Script,
            HtmlTag.Section,
            HtmlTag.Select,
            HtmlTag.Style,
            HtmlTag.Summary,
            HtmlTag.Table,
            HtmlTag.Tbody,
            HtmlTag.Tfoot,
            HtmlTag.Thead,
            HtmlTag.Td,
            HtmlTag.Template,
            HtmlTag.Textarea,
            HtmlTag.Th,
            HtmlTag.Title,
            HtmlTag.Tr,
            HtmlTag.Ul,
            HtmlTag.Wbr,
            HtmlTag.Xmp);
        Add(
            traits,
            GeneralScopes,
            HtmlTag.Caption,
            HtmlTag.Applet,
            HtmlTag.Html,
            HtmlTag.Marquee,
            HtmlTag.Object,
            HtmlTag.Table,
            HtmlTag.Td,
            HtmlTag.Template,
            HtmlTag.Th,
            HtmlTag.Select);
        Add(traits, ElementTraits.ListItemScopeBoundary, HtmlTag.Ol, HtmlTag.Ul);
        Add(traits, ElementTraits.ButtonScopeBoundary, HtmlTag.Button);
        Add(traits, TableScopes, HtmlTag.Html, HtmlTag.Template);
        Add(traits, ElementTraits.TableScopeBoundary, HtmlTag.Table);
        Add(traits, ElementTraits.TableBodyScopeBoundary, HtmlTag.Tbody, HtmlTag.Tfoot, HtmlTag.Thead);
        Add(traits, ElementTraits.TableRowScopeBoundary, HtmlTag.Tr);
        Add(
            traits,
            ElementTraits.ImpliedEndTag,
            HtmlTag.Dd,
            HtmlTag.Dt,
            HtmlTag.Li,
            HtmlTag.Option,
            HtmlTag.Optgroup,
            HtmlTag.P,
            HtmlTag.Rb,
            HtmlTag.Rp,
            HtmlTag.Rt,
            HtmlTag.Rtc);
        Add(traits, ElementTraits.FosterParenting, HtmlTag.Table, HtmlTag.Tbody, HtmlTag.Tfoot, HtmlTag.Thead, HtmlTag.Tr);
        Add(traits, ElementTraits.Heading, HtmlTag.H1, HtmlTag.H2, HtmlTag.H3, HtmlTag.H4, HtmlTag.H5, HtmlTag.H6);
        return traits;
    }

    private static void Add(ElementTraits[] traits, ElementTraits added, params ReadOnlySpan<HtmlTag> tags)
    {
        foreach (var tag in tags)
        {
            traits[(int)tag] |= added;
        }
    }
}
