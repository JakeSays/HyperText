// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Threading;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using HyperText.Style.Values;

namespace HyperText.Layout.Pagination;

// Lays out a document in pages. The style engine needs an environment for paper, and the tree must
// not be in use for a window.
internal sealed class DocumentPaginator
{
    private readonly LayoutTree _tree;
    private readonly PaperSettings _settings;
    private PageStyles _styles;

    // How many pixels of the document are beside each other where the style of the page defines
    // one.
    private float _density;

    // The state of the layout between two pages
    private BlockBreakToken? _token;
    private string? _pageName;

    public DocumentPaginator(LayoutTree tree, PaperSettings settings)
    {
        _tree = tree;
        _settings = settings;
        _density = 1 / settings.Scale;
        _styles = tree.Engine.CreatePageStyles(settings.Defaults);
    }

    // The environment for a document on this paper. Conditions about the width relate to the paper
    // with its margins as the host defines them.
    public static MediaEnvironment CreateMedia(PaperSettings settings)
    {
        var defaults = settings.Defaults;
        var width = MathF.Max(0, defaults.Width - defaults.MarginLeft - defaults.MarginRight) / settings.Scale;
        var height = MathF.Max(0, defaults.Height - defaults.MarginTop - defaults.MarginBottom) / settings.Scale;
        return new MediaEnvironment(width, height, defaults.Width, defaults.Height, isPrint: true);
    }

    public PageSequence Paginate(CancellationToken cancellationToken = default)
    {
        var viewport = FindFirstPageArea(null);
        var sequence = LayoutPages(viewport, cancellationToken);
        var newViewport = FindFirstPageArea(sequence.Pages[0].Name);
        if (newViewport != viewport)
        {
            // The first page turned out to have a name, and therefore another size.
            viewport = newViewport;
            sequence = LayoutPages(viewport, cancellationToken);
        }

        // If the content is too wide, all pages shrink. If it does not even fit then, the paper
        // cuts it off.
        var shrinkFactor = MathF.Min(FindOverflow(sequence), _settings.MaximumShrinkFactor);
        if (shrinkFactor > 1)
        {
            _density *= shrinkFactor;
            sequence = LayoutPages(FindFirstPageArea(sequence.Pages[0].Name), cancellationToken);
        }

        LayoutMargins(sequence, cancellationToken);
        return sequence;
    }

    // The margins can contain the number of pages, so this is the last step.
    private void LayoutMargins(PageSequence sequence, CancellationToken cancellationToken)
    {
        var root = _tree.Document.DocumentElement?.RenderingData as ElementStyle;
        var counters = new PageCounters(root?.Style, sequence.Pages.Length);
        foreach (var page in sequence.Pages)
        {
            cancellationToken.ThrowIfCancellationRequested();
            page.MarginBoxes = new PageMarginLayout(_tree, _styles, counters, _settings.UnprintableMargin, page).Run();
        }
    }

    // Units such as "vw" relate to the content area of the first page.
    private Vector2 FindFirstPageArea(string? name)
    {
        var style = _styles.GetPageStyle(0, name);
        var area = style.Direction.ToPhysical(new PagePlacement(_tree, style, _settings).ContentSize);
        return new Vector2(area.Width.ToSingle(), area.Height.ToSingle()) * _density;
    }

    private PageSequence LayoutPages(Vector2 viewport, CancellationToken cancellationToken)
    {
        ChangeViewport(viewport, cancellationToken);
        _tree.StartPages(new PhysicalSize(LayoutUnit.FromPixels(viewport.X), LayoutUnit.FromPixels(viewport.Y)), cancellationToken);
        _token = null;
        _pageName = null;
        var pages = ImmutableArray.CreateBuilder<PageFragment>();
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (pages.Count == _settings.MaximumPageCount)
            {
                return new PageSequence(pages.DrainToImmutable(), true);
            }

            pages.Add(LayoutPage(pages.Count));
        }
        while (_token is not null);

        var isIncomplete = false;
        if (pages.Any(static page => page.Content.HasPostponedBoxes))
        {
            var paginator = new PageBoxPaginator(_tree, pages.ToImmutable(), CreateEmptyPage);
            paginator.Run();
            paginator.AddRepeatedBoxes();
        }

        return new PageSequence(pages.DrainToImmutable(), isIncomplete);

        // A page after the end of the document, for something that is not in the normal flow
        BoxFragment? CreateEmptyPage()
        {
            if (pages.Count == _settings.MaximumPageCount)
            {
                isIncomplete = true;
                return null;
            }

            var last = pages[^1];
            var blockSize = last.Content.GetSize(_tree.Root.Style.Direction).Block;
            var token = BlockBreakToken.CreateEnd(_tree.Root, last.PreviousBlockSize + blockSize);
            var page = LayoutPage(pages.Count, _pageName, token, out _);
            pages.Add(page);
            return page.Content;
        }
    }

    private void ChangeViewport(Vector2 viewport, CancellationToken cancellationToken)
    {
        if (_tree.Header is { } header)
        {
            ChangeViewport(header, viewport, cancellationToken);
        }

        if (ChangeViewport(_tree, viewport, cancellationToken))
        {
            _styles = _tree.Engine.CreatePageStyles(_settings.Defaults);
        }
    }

    // The result is true if there are new styles.
    private static bool ChangeViewport(LayoutTree tree, Vector2 viewport, CancellationToken cancellationToken)
    {
        var engine = tree.Engine;
        var environment = engine.Environment;
        if (environment.Media.ViewportWidth == viewport.X && environment.Media.ViewportHeight == viewport.Y)
        {
            return false;
        }

        engine.ChangeEnvironment(environment.WithMedia(environment.Media.WithViewport(viewport.X, viewport.Y), environment.Zoom));
        if (engine.Update(cancellationToken) is StyleChange.None)
        {
            return false;
        }

        tree.Update(cancellationToken);
        return true;
    }

    private PageFragment LayoutPage(int index)
    {
        var token = _token;
        var page = LayoutPage(index, _pageName, token, out var name);
        if (name != _pageName)
        {
            // The name of the page comes from the content, and with the name, the size can be
            // another one.
            _pageName = name;
            page = LayoutPage(index, name, token, out _);
        }

        return page;
    }

    private PageFragment LayoutPage(int index, string? name, BlockBreakToken? token, out string? contentName)
    {
        const float MinimumSize = 1;
        var style = _styles.GetPageStyle(index, name);
        var placement = new PagePlacement(_tree, style, _settings);
        var ignoresDocument = placement.ContentSize.Inline.ToSingle() < MinimumSize || placement.ContentSize.Block.ToSingle() < MinimumSize;
        if (ignoresDocument)
        {
            // Nothing would fit between the margins of the document.
            style = _styles.GetPageStyle(index, name, 1, true);
            placement = new PagePlacement(_tree, style, _settings);
        }

        // The border of the page does not get another scale together with the content.
        var contentStyle = _density == 1
            ? style
            : _styles.GetPageStyle(index, name, _density, ignoresDocument);
        var size = style.Direction.ToLogical(PageSizes.FindSize(style, _settings));
        var scaledSize = new LogicalSize(size.Inline.Scale(_density), size.Block.Scale(_density));
        var box = new PageBox(_tree, contentStyle, scaledSize, _settings.UnprintableMargin.Scale(_density));
        var area = style.Direction.ToPhysical(box.ContentSize);
        var result = _tree.LayoutPage(
            new PhysicalSize(LayoutUnit.FromPixels(area.Width.ToCeiling()), LayoutUnit.FromPixels(area.Height.ToCeiling())),
            token);
        contentName = result.Breaks!.PageName;
        _token = result.FindBlockToken();
        return new PageFragment(
            index,
            name,
            style,
            placement,
            box,
            result.Box,
            token?.ConsumedBlockSize ?? LayoutUnit.Zero,
            placement.Scale / _density);
    }

    // How much wider the content is than the page, as a factor
    private float FindOverflow(PageSequence sequence)
    {
        var factor = 1f;
        foreach (var page in sequence.Pages)
        {
            var content = _tree.MeasureOverflow(page.Content);
            var direction = page.Content.Style.Direction;
            var size = direction.ToLogical(page.Content.Size).Inline.ToSingle();
            factor = MathF.Max(factor, direction.ToLogical(content).Inline.ToSingle() / size);
        }

        return factor;
    }
}
