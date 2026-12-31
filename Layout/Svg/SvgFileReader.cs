// Copyright (C) 2006 Eric Seidel <eric@webkit.org>
// Copyright (C) 2008, 2009 Apple Inc. All rights reserved.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Threading;
using HyperText.Dom.Svg;
using HyperText.Dom.Uris;
using HyperText.Layout.Boxes;
using HyperText.Parsing;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// Reads the SVG files that a page displays as images. Each one is a document of its own.
internal static class SvgFileReader
{
    private const string ContentType = "image/svg+xml";

    // Whether the file could contain SVG. All formats for pixels start with something else.
    public static bool IsCandidate(ReadOnlySpan<byte> file)
    {
        // The marks for the encoding, and the empty half of characters in UTF-16
        ReadOnlySpan<byte> ignoredBytes = [0xEF, 0xBB, 0xBF, 0xFE, 0xFF, 0, (byte)' ', (byte)'\t', (byte)'\r', (byte)'\n'];
        var start = file.IndexOfAnyExcept(ignoredBytes);
        return start >= 0 && file[start] == (byte)'<';
    }

    // The result is null if the file is not valid. As in browsers, a single mistake in the markup
    // is enough for that. The URI only matters if other files are relative to it.
    public static SvgRootElement? Read(string markup, XmlParserOptions options, string? uri = null)
    {
        var result = new XmlParser(options).ParseDocument(markup, ContentType, CancellationToken.None);
        if (result is not { Error: null, Outcome: XmlParseOutcome.Complete, Document.DocumentElement: SvgRootElement root })
        {
            return null;
        }

        if (uri is not null && !DataUri.IsData(uri) && WebUri.Parse(uri) is not null)
        {
            root.Document.Uri = uri;
        }

        return root;
    }

    // The size of the file as an image. The URI of the image can select a part of the file with a
    // view box of its own.
    public static ReplacedContent FindNaturalSize(StyleEngine styles, SvgRootElement root, SvgView? part, CancellationToken cancellationToken)
    {
        styles.Update(cancellationToken);
        var style = styles.GetStyle(root).Style;
        if (style.Box.Display.IsNone)
        {
            return ReplacedContent.Undefined;
        }

        // If its size is not fixed, an image that does not keep its ratio always fills the
        // available space.
        var content = SvgContent.Create(styles, root, style, part);
        return content is { Width: not null, Height: not null } || root.AspectRatio.Alignment is not SvgAlignment.None
            ? content
            : ReplacedContent.Undefined;
    }
}
