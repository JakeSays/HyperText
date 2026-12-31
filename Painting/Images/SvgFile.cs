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
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using DrawingKey = (HyperText.Painting.Images.SvgFileView View, System.Numerics.Vector2 Size, System.Numerics.Vector2 Scale, bool IsDark);

namespace HyperText.Painting.Images;

// An SVG file that a page displays as an image. It is a document of its own, and its layout depends
// on the size of the image.
internal sealed class SvgFile : ImageFile
{
    private readonly ImageStore _store;
    private readonly string _markup;
    private readonly SvgRootElement _root;
    private readonly SvgFileView _wholeFile;

    // The parts that URIs select, with the text after the number sign as the key
    private readonly Dictionary<string, SvgFileView> _parts = new(StringComparer.Ordinal);
    private readonly SvgAnimation _animation;
    private readonly Dictionary<DrawingKey, AnimatedDrawing> _drawings = [];
    private ImageFileSettings _settings;
    private PageRenderer _renderer;

    // Only for a file whose elements a page uses
    private LayoutTree? _tree;

    // Whether the animations of the style sheets run or wait. Otherwise, the file looks as if they
    // were finished.
    private bool _hasClock;
    private int? _maximumIterationCount;
    private bool _hasReducedMotion;

    // The style sheets are only known after the first drawing.
    public override ImageAnimation? Animation => HasStyleAnimations || _renderer.Images.HasAnimations
        ? _animation
        : null;

    private bool HasStyleAnimations => !_renderer.Styles.Animations.IsEmpty;

    private SvgFile(ImageStore store, string markup, SvgRootElement root)
    {
        _store = store;
        _markup = markup;
        _root = root;
        _animation = new SvgAnimation(this);
        _animation.Appeared += store.NotifyAnimationAppeared;
        _settings = store.FileSettings;
        _renderer = CreateRenderer();
        _wholeFile = CreateView(null);
    }

    // The result is null if the file is not valid. An image can contain others as data, so the
    // depth is limited.
    public static SvgFile? Create(ReadOnlySpan<byte> file, ImageStore store)
    {
        return RuntimeHelpers.TryEnsureSufficientExecutionStack()
            ? Create(XmlDecoder.Decode(file, null).Text, store)
            : null;
    }

    // The URI only matters if other files are relative to it.
    private static SvgFile? Create(string markup, ImageStore store, string? uri = null)
    {
        return SvgFileReader.Read(markup, store.FileSettings.Limits.SvgFiles, uri) is { } root
            ? new SvgFile(store, markup, root)
            : null;
    }

    // The same file for the images of another page, which can have other settings and run on
    // another thread
    public SvgFile? CreateCopy(ImageStore store, string? uri = null)
    {
        return Create(_markup, store, uri);
    }

    // The part that a URI with this text after the number sign selects. If the text is empty or
    // does not mean anything, that is the whole file.
    public override SvgFileView FindPart(string fragment)
    {
        if (fragment.Length == 0)
        {
            return _wholeFile;
        }

        if (!_parts.TryGetValue(fragment, out var part))
        {
            part = SvgView.Find(_root, fragment) is { } view
                ? CreateView(view)
                : _wholeFile;
            _parts.Add(fragment, part);
        }

        return part;
    }

    public override ReplacedContent CreateContent(float density)
    {
        return _wholeFile.CreateContent(density);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        return _wholeFile.GetImage(size, zoom, isDark);
    }

    // The scale is the factor by which the caller distorts the image.
    public PaintImage? GetImage(SvgFileView view, Vector2 size, Vector2 scale, float zoom, bool isDark)
    {
        // The window of the file has whole CSS pixels, while the image fills the exact size. The
        // painter compensates the difference.
        var exactSize = size / zoom;
        var windowSize = FindWindowSize(exactSize);
        if (windowSize is not { X: > 0, Y: > 0 } || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return null;
        }

        var drawing = GetDrawing((view, exactSize, scale, isDark));
        var animation = HasStyleAnimations
            ? drawing
            : null;
        return new DrawnImage(drawing.Steps, windowSize.X, windowSize.Y, animation);
    }

    // The animations of the images in the file
    public ImageAnimation[] FindInnerAnimations()
    {
        return _renderer.Images.GetAnimations();
    }

    // When the style sheets change something again, in the time of the file. The result is null if
    // nothing changes anymore.
    public double? FindNextTime()
    {
        return _renderer.FindNextAnimationTime();
    }

    // Whether at least one of the drawings is visible.
    public bool CheckVisibility()
    {
        var isVisible = false;
        foreach (var drawing in _drawings.Values)
        {
            isVisible |= drawing.CheckVisibility();
        }

        return isVisible;
    }

    // Draws what the file looks like now. An image that nobody sees waits until it is visible
    // again.
    public void DrawCurrentMoment(bool isWaiting = false)
    {
        foreach (var (key, drawing) in _drawings)
        {
            if (drawing.CheckVisibility())
            {
                drawing.ChangeSteps(Draw(key, CancellationToken.None), isWaiting);
            }
            else
            {
                drawing.IsOutdated = true;
            }
        }
    }

    public void RestartAnimations()
    {
        UpdateClock();
        _renderer.Styles.RestartAnimations();
        DrawCurrentMoment(true);
    }

    private static Vector2 FindWindowSize(Vector2 size)
    {
        return new Vector2(MathF.Round(size.X, MidpointRounding.AwayFromZero), MathF.Round(size.Y, MidpointRounding.AwayFromZero));
    }

    private static StyleEnvironment CreateEnvironment(ImageFileSettings settings, MediaEnvironment media)
    {
        return settings.Environment.WithMedia(media, 1);
    }

    // The images and fonts in the file have to be a part of it, because a file never loads others.
    private PageRenderer CreateRenderer()
    {
        var environment = CreateEnvironment(_settings, new MediaEnvironment());
        var renderer = new PageRenderer(_root.Document, environment, _settings.Fonts, _settings.FontRendering, _settings.Limits);
        renderer.Images.IsBlocking = true;
        renderer.Images.HasStillImages = _store.HasStillImages;
        renderer.Images.AnimationAppeared += _animation.Resume;
        renderer.Fonts.IsBlocking = true;
        ChangeClock(renderer);
        return renderer;
    }

    private void ChangeClock(PageRenderer renderer)
    {
        Func<double>? clock = _hasClock
            ? () => _animation.Time
            : null;
        renderer.ChangeClock(clock, _maximumIterationCount);
    }

    // Uses the current settings of the page and of the user for the animations.
    private void UpdateClock()
    {
        var hasClock = _store.PlaysAnimations || _animation.HasUserChoice;
        var hasReducedMotion = _store.HasReducedMotion && !_animation.HasUserChoice;
        if (hasClock == _hasClock && hasReducedMotion == _hasReducedMotion && _store.MaximumIterationCount == _maximumIterationCount)
        {
            return;
        }

        _hasClock = hasClock;
        _hasReducedMotion = hasReducedMotion;
        _maximumIterationCount = _store.MaximumIterationCount;
        ChangeClock(_renderer);
        foreach (var drawing in _drawings.Values)
        {
            drawing.IsOutdated = true;
        }
    }

    private SvgFileView CreateView(SvgView? part)
    {
        return new SvgFileView(this, SvgFileReader.FindNaturalSize(_renderer.Styles, _root, part, _store.CancellationToken), part);
    }

    // The styles and boxes of the file, for a page that uses single elements of it. As in Chrome,
    // animations do not run there.
    public LayoutTree GetTree()
    {
        UpdateSettings();
        return _tree ??= _renderer.CreateTree(_store.CancellationToken);
    }

    // The fonts or the limits of the page can be others than before.
    private void UpdateSettings()
    {
        if (_settings == _store.FileSettings)
        {
            return;
        }

        _settings = _store.FileSettings;
        _renderer.Dispose();
        _renderer = CreateRenderer();
        _drawings.Clear();
        _tree = null;
    }

    private AnimatedDrawing GetDrawing(DrawingKey key)
    {
        UpdateSettings();
        UpdateClock();
        if (!_drawings.TryGetValue(key, out var drawing))
        {
            drawing = new AnimatedDrawing(Draw(key, _store.CancellationToken), _animation.Resume);
            _drawings.Add(key, drawing);
        }
        else if (drawing.IsOutdated)
        {
            drawing.ChangeSteps(Draw(key, _store.CancellationToken), true);
        }

        return drawing;
    }

    private DisplayList Draw(DrawingKey key, CancellationToken cancellationToken)
    {
        var windowSize = FindWindowSize(key.Size);
        var media = new MediaEnvironment(windowSize.X, windowSize.Y, isDark: key.IsDark, hasReducedMotion: _hasReducedMotion);
        _renderer.ChangeEnvironment(CreateEnvironment(_settings, media), _settings.Fonts, _settings.FontRendering);
        var window = new PhysicalSize(LayoutUnit.FromPixels(windowSize.X), LayoutUnit.FromPixels(windowSize.Y));
        var container = new PhysicalSize(LayoutUnit.Floor(key.Size.X), LayoutUnit.Floor(key.Size.Y));
        _renderer.Styles.ChangeTarget(key.View.Part?.Target);
        return _renderer.RenderImage(window, container, key.View, key.Scale, cancellationToken);
    }
}
