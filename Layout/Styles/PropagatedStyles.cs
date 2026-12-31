// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style;

namespace HyperText.Layout.Styles;

// Some styles of the body stand for the whole page: its direction, its overflow and its background.
internal static class PropagatedStyles
{
    // The body if its styles count for the page, or null. The property "contain" on it or on the
    // root element prevents this.
    public static Element? FindBody(Document document)
    {
        return document.DocumentElement is HtmlElement { Tag: HtmlTag.Html } root
            && document.Body is { } body
            && !IsContained(root)
            && !IsContained(body)
            ? body
            : null;
    }

    private static bool IsContained(Element element)
    {
        if (element.RenderingData is not ElementStyle { Style: var style })
        {
            return false;
        }

        var containment = style.Containment;
        return style.Box.Display.IsInline
            ? containment.HasFlag(Containment.Style)
            : containment != Containment.None;
    }
}
