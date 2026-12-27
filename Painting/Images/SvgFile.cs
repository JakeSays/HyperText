// Copyright (C) 2006 Eric Seidel <eric@webkit.org>
// Copyright (C) 2008, 2009 Apple Inc. All rights reserved.
// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;
using Std.Html.Dom;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Display;
using Std.Html.Painting.Pages;
using Std.Html.Parsing;
using Std.Html.Style.Environment;

namespace Std.Html.Painting.Images;

// An SVG file that a page displays as an image. It is a document of its own, and its layout depends on the size of the image.
internal sealed class SvgFile : ImageFile
{
    private const string ContentType = "image/svg+xml";

    private readonly ImageStore _store;
    private readonly SvgRootElement _root;
    private readonly ReplacedContent _naturalSize;
    private readonly Dictionary<(Vector2 Size, bool IsDark), DisplayList> _drawings = [];
    private ImageFileSettings _settings;
    private PageRenderer _renderer;

    private SvgFile(ImageStore store, SvgRootElement root)
    {
        _store = store;
        _root = root;
        _settings = store.FileSettings;
        _renderer = CreateRenderer(root.Document, _settings);
        _naturalSize = FindNaturalSize();
    }

    // Whether the file could contain SVG. All formats for pixels start with something else.
    public static bool IsCandidate(ReadOnlySpan<byte> file)
    {
        // The marks for the encoding, and the empty half of characters in UTF-16
        ReadOnlySpan<byte> ignoredBytes = [0xEF, 0xBB, 0xBF, 0xFE, 0xFF, 0, (byte)' ', (byte)'\t', (byte)'\r', (byte)'\n'];
        var start = file.IndexOfAnyExcept(ignoredBytes);
        return start >= 0 && file[start] == (byte)'<';
    }

    // The result is null if the file is not valid. As in browsers, a single mistake in the markup is enough for that. An image
    // can contain others as data, so the depth is limited.
    public static SvgFile? Create(ReadOnlySpan<byte> file, ImageStore store)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        var markup = XmlDecoder.Decode(file, null).Text;
        var result = new XmlParser(store.FileSettings.Limits.SvgFiles).ParseDocument(markup, ContentType, CancellationToken.None);
        return result is { Error: null, Outcome: XmlParseOutcome.Complete, Document.DocumentElement: SvgRootElement root }
            ? new SvgFile(store, root)
            : null;
    }

    public override ReplacedContent CreateContent(float density)
    {
        return _naturalSize.Scale(1 / density, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        // The window of the file has whole CSS pixels, while the image fills the exact size. The painter compensates the
        // difference.
        var exactSize = size / zoom;
        var windowSize = new Vector2(
            MathF.Round(exactSize.X, MidpointRounding.AwayFromZero),
            MathF.Round(exactSize.Y, MidpointRounding.AwayFromZero));
        return windowSize is { X: > 0, Y: > 0 } && RuntimeHelpers.TryEnsureSufficientExecutionStack()
            ? new DrawnImage(GetDrawing(exactSize, windowSize, isDark), windowSize.X, windowSize.Y)
            : null;
    }

    // The images in the file have to be a part of it, because a file never loads others.
    private static PageRenderer CreateRenderer(Document document, ImageFileSettings settings)
    {
        var environment = CreateEnvironment(settings, new MediaEnvironment());
        var renderer = new PageRenderer(document, environment, settings.Fonts, settings.FontRendering, settings.Limits);
        renderer.Images.IsBlocking = true;
        return renderer;
    }

    private static StyleEnvironment CreateEnvironment(ImageFileSettings settings, MediaEnvironment media)
    {
        return settings.Environment.WithMedia(media, 1);
    }

    private ReplacedContent FindNaturalSize()
    {
        _renderer.Styles.Update(_store.CancellationToken);
        var style = _renderer.Styles.GetStyle(_root).Style;
        if (style.Box.Display.IsNone)
        {
            return ReplacedContent.Undefined;
        }

        // If its size is not fixed, an image that does not keep its ratio always fills the available space.
        var content = SvgContent.Create(_renderer.Styles, _root, style);
        return content is { Width: not null, Height: not null } || _root.AspectRatio.Alignment is not SvgAlignment.None
            ? content
            : ReplacedContent.Undefined;
    }

    private DisplayList GetDrawing(Vector2 size, Vector2 windowSize, bool isDark)
    {
        if (_settings != _store.FileSettings)
        {
            _settings = _store.FileSettings;
            _renderer.Dispose();
            _renderer = CreateRenderer(_root.Document, _settings);
            _drawings.Clear();
        }

        if (!_drawings.TryGetValue((size, isDark), out var drawing))
        {
            var media = new MediaEnvironment(windowSize.X, windowSize.Y, isDark: isDark);
            _renderer.ChangeEnvironment(CreateEnvironment(_settings, media), _settings.Fonts, _settings.FontRendering);
            var window = new PhysicalSize(LayoutUnit.FromPixels(windowSize.X), LayoutUnit.FromPixels(windowSize.Y));
            var container = new PhysicalSize(LayoutUnit.Floor(size.X), LayoutUnit.Floor(size.Y));
            drawing = _renderer.RenderImage(window, container, _store.CancellationToken);
            _drawings.Add((size, isDark), drawing);
        }

        return drawing;
    }
}
