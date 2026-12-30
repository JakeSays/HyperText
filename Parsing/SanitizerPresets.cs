// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;

namespace HyperText.Parsing;

// The lists that the HTML Standard defines for sanitizers.
internal static class SanitizerPresets
{
    // Each line is an element, followed by the attributes that only this element keeps.
    private const string HtmlElements = """
        a href hreflang type
        abbr
        address
        article
        aside
        b
        bdi
        bdo
        blockquote cite
        body
        br
        caption
        cite
        code
        col span
        colgroup span
        data value
        dd
        del cite datetime
        dfn
        div
        dl
        dt
        em
        figcaption
        figure
        footer
        h1
        h2
        h3
        h4
        h5
        h6
        head
        header
        hgroup
        hr
        html
        i
        ins cite datetime
        kbd
        li value
        main
        mark
        menu
        nav
        ol reversed start type
        p
        pre
        q
        rp
        rt
        ruby
        s
        samp
        search
        section
        small
        span
        strong
        sub
        sup
        table
        tbody
        td colspan headers rowspan
        tfoot
        th abbr colspan headers rowspan scope
        thead
        time datetime
        title
        tr
        u
        ul
        var
        wbr
        """;

    private const string SvgElements = """
        a href hreflang type
        circle cx cy pathLength r
        defs
        desc
        ellipse cx cy pathLength rx ry
        foreignObject height width x y
        g
        line pathLength x1 x2 y1 y2
        marker markerHeight markerUnits markerWidth orient preserveAspectRatio refX refY viewBox
        metadata
        path d pathLength
        polygon pathLength points
        polyline pathLength points
        rect height pathLength rx ry width x y
        svg height preserveAspectRatio viewBox width x y
        text dx dy lengthAdjust rotate textLength x y
        textPath lengthAdjust method path side spacing startOffset textLength
        title
        tspan dx dy lengthAdjust rotate textLength x y
        """;

    private const string MathMlElements = """
        math
        merror
        mfrac
        mi
        mmultiscripts
        mn
        mo fence form largeop lspace maxsize minsize movablelimits rspace separator stretchy symmetric
        mover accent
        mpadded depth height lspace voffset width
        mphantom
        mprescripts
        mroot
        mrow
        ms
        mspace depth height width
        msqrt
        mstyle
        msub
        msubsup
        msup
        mtable
        mtd columnspan rowspan
        mtext
        mtr
        munder accentunder
        munderover accent accentunder
        semantics
        """;

    private const string GeneralAttributes = """
        alignment-baseline baseline-shift clip-path clip-rule color color-interpolation cursor dir direction display
        displaystyle dominant-baseline fill fill-opacity fill-rule font-family font-size font-size-adjust font-stretch
        font-style font-variant font-weight lang letter-spacing marker-end marker-mid marker-start mathbackground mathcolor
        mathsize opacity paint-order pointer-events scriptlevel shape-rendering stop-color stop-opacity stroke
        stroke-dasharray stroke-dashoffset stroke-linecap stroke-linejoin stroke-miterlimit stroke-opacity stroke-width
        text-anchor text-decoration text-overflow text-rendering title transform transform-origin unicode-bidi vector-effect
        visibility white-space word-spacing writing-mode
        """;

    private const string EventAttributes = """
        onabort onactivate onafterprint onanimationcancel onanimationend onanimationiteration onanimationstart onautofill
        onauxclick onbeforecopy onbeforecut onbeforefilter onbeforeinput onbeforepaste onbeforeprint onbeforetoggle
        onbeforeunload onbegin onblur oncancel oncanplay oncanplaythrough onchange onclick onclose oncommand
        oncontentvisibilityautostatechange oncontextlost oncontextmenu oncontextrestored oncopy oncuechange oncut ondblclick
        ondrag ondragend ondragenter ondragleave ondragover ondragstart ondrop ondurationchange onemptied onend onended
        onerror onfocus onfocusin onfocusout onformdata ongotpointercapture onhashchange oninput oninstallresult oninvalid
        onkeydown onkeypress onkeyup onlanguagechange onload onloadeddata onloadedmetadata onloadstart onlocation
        onlostpointercapture onmessage onmessageerror onmousedown onmouseenter onmouseleave onmousemove onmouseout
        onmouseover onmouseup onmousewheel onmove onoffline ononline onorientationchange onpagehide onpageshow onpaste
        onpause onplay onplaying onpointercancel onpointerdown onpointerenter onpointerleave onpointermove onpointerout
        onpointerover onpointerrawupdate onpointerup onpopstate onprogress onpromptaction onpromptdismiss onratechange
        onrepeat onreset onresize onscroll onscrollend onscrollsnapchange onscrollsnapchanging onsearch
        onsecuritypolicyviolation onseeked onseeking onselect onselectionchange onselectstart onshow onslotchange onstalled
        onstream onstorage onsubmit onsuspend ontimeupdate ontimezonechange ontoggle ontouchcancel ontouchend ontouchmove
        ontouchstart ontransitionend onunload onvalidationstatuschange onvolumechange onwaiting onwebkitanimationend
        onwebkitanimationiteration onwebkitanimationstart onwebkitfullscreenchange onwebkitfullscreenerror
        onwebkittransitionend onwheel
        """;

    // The rules of a sanitizer whose creator does not specify any.
    public static HtmlSanitizerConfiguration Default { get; } = new(
        allowedElements: [.. ParseElements(MarkupNamespace.Html, HtmlElements), .. ParseElements(MarkupNamespace.Svg, SvgElements), .. ParseElements(MarkupNamespace.MathMl, MathMlElements)],
        allowedAttributes: ParseAttributes(GeneralAttributes),
        allowedInstructions: [],
        keepsComments: false,
        keepsDataAttributes: false,
        keepsJavaScriptAddresses: false);

    // The elements that can run scripts or load other pages.
    public static ImmutableArray<ElementName> UnsafeElements { get; } =
    [
        HtmlElementNames.GetElementName(HtmlTag.Embed),
        HtmlElementNames.GetElementName(HtmlTag.Frame),
        HtmlElementNames.GetElementName(HtmlTag.Iframe),
        HtmlElementNames.GetElementName(HtmlTag.Object),
        HtmlElementNames.GetElementName(HtmlTag.Script),
        HtmlElementNames.GetElementName(HtmlTag.Base),
        SvgElementNames.Script,
        SvgElementNames.Use,
    ];

    public static ImmutableList<AttributeName> UnsafeAttributes { get; } = ParseAttributes(EventAttributes);

    // The roots of the three languages. Their content cannot stay if they disappear.
    public static ImmutableArray<ElementName> IrreplaceableElements { get; } =
    [
        HtmlElementNames.GetElementName(HtmlTag.Html),
        SvgElementNames.Svg,
        MathMlElementNames.Math,
    ];

    private static ImmutableList<SanitizerElement> ParseElements(MarkupNamespace markupNamespace, string lines)
    {
        return lines.Split('\n')
            .Select(line => ParseElement(markupNamespace, line))
            .ToImmutableList();
    }

    private static SanitizerElement ParseElement(MarkupNamespace markupNamespace, string line)
    {
        var words = line.Split(' ', 2);
        var name = ElementName.Create(markupNamespace, words[0]);
        var attributes = words is [_, var list]
            ? ParseAttributes(list)
            : [];
        return new SanitizerElement(name, attributes, null);
    }

    private static ImmutableList<AttributeName> ParseAttributes(string words)
    {
        return words.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(word => AttributeName.Create(MarkupNamespace.None, word))
            .ToImmutableList();
    }
}
