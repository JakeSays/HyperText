/*
 * Copyright (C) 2011 Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are
 * met:
 *
 * 1. Redistributions of source code must retain the above copyright
 * notice, this list of conditions and the following disclaimer.
 *
 * 2. Redistributions in binary form must reproduce the above
 * copyright notice, this list of conditions and the following disclaimer
 * in the documentation and/or other materials provided with the
 * distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY GOOGLE INC. AND ITS CONTRIBUTORS
 * "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
 * LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
 * A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL GOOGLE INC.
 * OR ITS CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
 * SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
 * LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
 * DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
 * THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom;

namespace HyperText.Parsing;

// Describes an error at the start of the document, as Chromium does.
internal static class XmlErrorBox
{
    private const string BoxStyle = "display: block; white-space: pre; border: 2px solid #c77; padding: 0 1em 0 1em; margin: 1em; background-color: #fdd; color: black";
    private const string MessageStyle = "font-family:monospace;font-size:12px";
    private const string ImageStyle = "html, body { height: 100% } parsererror + svg { width: 100%; height: 100% }";

    public static void Insert(Document document, XmlParseError error)
    {
        var parent = document.DocumentElement switch
        {
            null => CreatePage(document),
            { Name.Namespace: MarkupNamespace.Svg } image => WrapImage(document, image),
            var root => root,
        };
        parent.InsertBeforeUnchecked(CreateBox(document, error), parent.FirstChild);
    }

    private static Element CreatePage(Document document)
    {
        var html = document.CreateElement(HtmlTag.Html);
        var body = document.CreateElement(HtmlTag.Body);
        html.AppendChildUnchecked(body);
        document.AppendChildUnchecked(html);
        return body;
    }

    // An image cannot contain the box, so it becomes a part of a page.
    private static Element WrapImage(Document document, Element image)
    {
        document.RemoveChildUnchecked(image);
        var body = CreatePage(document);
        var head = document.CreateElement(HtmlTag.Head);
        var style = document.CreateElement(HtmlTag.Style);
        style.AppendChildUnchecked(document.CreateText(ImageStyle));
        head.AppendChildUnchecked(style);
        body.Parent!.InsertBeforeUnchecked(head, body);
        body.AppendChildUnchecked(image);
        return body;
    }

    private static Element CreateBox(Document document, XmlParseError error)
    {
        var name = document.GetElementName(MarkupNamespace.Html, "parsererror");
        var box = CreateElement(document, name, BoxStyle);
        box.AppendChildUnchecked(CreateHeading(document, "This page contains the following errors:"));
        var message = CreateElement(document, HtmlElementNames.GetElementName(HtmlTag.Div), MessageStyle);
        message.AppendChildUnchecked(document.CreateText($"error on line {error.Line} at column {error.Column}: {error.Message}\n"));
        box.AppendChildUnchecked(message);
        box.AppendChildUnchecked(CreateHeading(document, "Below is a rendering of the page up to the first error."));
        return box;
    }

    private static Element CreateHeading(Document document, string text)
    {
        var heading = document.CreateElement(HtmlTag.H3);
        heading.AppendChildUnchecked(document.CreateText(text));
        return heading;
    }

    private static Element CreateElement(Document document, ElementName name, string style)
    {
        var attribute = new ElementAttribute(HtmlAttributeNames.Style, style);
        return document.CreateElement(name, document.GetSharedAttributes([attribute]));
    }
}
