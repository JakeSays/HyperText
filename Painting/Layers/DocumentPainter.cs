// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Pagination;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Fonts;
using HyperText.Painting.Forms;
using HyperText.Painting.Formulas;
using HyperText.Painting.Geometry;
using HyperText.Painting.Outlines;
using HyperText.Painting.Pages;
using HyperText.Painting.Planes;
using HyperText.Painting.Scrolling;
using HyperText.Painting.Svg;
using HyperText.Painting.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Layers;

// Creates the display list of a page. The order of drawing is that of the standard "CSS 2", appendix E.
internal sealed class DocumentPainter
{
    private readonly DisplayListBuilder _list;
    private readonly LayoutTree _tree;
    private readonly SkiaFontProvider _fonts;
    private readonly BackgroundPainter _backgrounds;
    private readonly BoxPainter _boxes;
    private readonly ScrollbarPainter _scrollbars;
    private readonly TablePainter _tables;
    private readonly TextPainter _texts;
    private readonly SvgScene _scene;
    private readonly SvgPainter _shapes;
    private readonly LayerCollector _layers = new();

    // The elements that draw lines at the texts of the current line
    private Dictionary<TextDecoration, DecoratingBox> _decoratingBoxes = CreateDecoratingBoxes();

    // The blocks in which the ends of such lines are not at the ends of the texts
    private readonly Dictionary<BoxFragment, DecorationSeries> _decorationSeries = [];

    // The blocks in which an element with a background or a border has several lines
    private readonly Dictionary<BoxFragment, InlineStrips> _strips = [];

    // The element whose background fills the whole page
    private readonly Element? _pageBackground;

    // Draws the background of the page together with the root element, or null if this has happened already.
    private Action? _rootBackground;

    // While the text of a box only serves as a mask, everything has this color.
    private PaintColor? _maskColor;

    // The plane of the current layer, and all planes in the same space, or null if the layer does not share its space
    private PlaneTransform _plane = PlaneTransform.Container;
    private PlaneRecorder? _recorder;

    private DocumentPainter(LayoutTree tree, SvgScene shapes, DisplayListBuilder list)
    {
        _tree = tree;
        _list = list;
        _fonts = shapes.Fonts;
        _backgrounds = new BackgroundPainter(_list, shapes, new PhysicalRect(tree.WindowPosition, tree.WindowSize));
        _boxes = new BoxPainter(_list, _backgrounds, shapes.Images);
        _scrollbars = new ScrollbarPainter(_list, _boxes);
        _tables = new TablePainter(_list, _boxes, _backgrounds, DrawTextMask);
        _texts = new TextPainter(_list, shapes);
        _scene = shapes;
        _shapes = new SvgPainter(_list, shapes);
        _pageBackground = FindPageBackground(tree.Document);
    }

    // The fragment is the result of the layout for the whole page. The size is that of the visible page, which can be larger than
    // the window.
    public static DisplayList Paint(LayoutTree tree, BoxFragment page, SvgScene shapes, PhysicalSize pageSize, PaintColor? paperColor = null)
    {
        var painter = new DocumentPainter(tree, shapes, new DisplayListBuilder(shapes.Limits));
        var pageRect = new PhysicalRect(default, pageSize);
        if (!tree.IsImage)
        {
            painter._list.Fill(PaintRect.Snap(pageRect), new SolidFill(paperColor ?? FindPaperColor(tree.Document)), default);
        }

        // The colors of the document never mix with what is behind the whole page.
        painter._list.Save();
        if (page is { Children: [var root, ..] } && StackingRules.HasGroupEffect(root.Fragment.Style) && !tree.IsImage)
        {
            // An effect of the root element also applies to the background of the page.
            painter._rootBackground = () => painter.DrawPageBackground(page, pageRect);
        }
        else
        {
            painter.DrawPageBackground(page, pageRect);
        }

        painter.DrawPages([new PaintLayer(page, default, null, null)]);
        painter._list.IsolateBlending();
        painter._list.Restore();
        tree.FollowsWindow |= painter._backgrounds.HasFixedImages;
        return painter._list.Build();
    }

    // Draws single texts of a finished page once more, on top of something that covers them.
    public static DocumentPainter CreateForTexts(DisplayListBuilder list, RenderedPage page)
    {
        return new DocumentPainter(page.Tree, page.Shapes, list);
    }

    // Draws a text in a line again. The style can be another one than before, but it needs to have the same font. The color is null for that of the style.
    public void DrawText(BoxFragment block, int index, PhysicalOffset offset, ComputedStyle style, PaintColor? color)
    {
        var line = FindLine(block, index);
        var parent = line;
        for (var i = line + 1; i < index; i++)
        {
            var item = block.Lines[i];
            if (i + item.DescendantCount < index)
            {
                i += item.DescendantCount;
            }
            else if (item.Kind is not LineItemKind.Annotation)
            {
                parent = i;
            }
        }

        FindDecoratingBoxes(block, index);
        var text = block.Lines[index];
        AddDecoratingBoxes(text.Style, text.Rect.Offset);

        // The lines of the other style are at the same places.
        var decorations = text.Style.Text.Decorations;
        for (var i = 0; i < decorations.Length; i++)
        {
            _decoratingBoxes[style.Text.Decorations[i]] = _decoratingBoxes[decorations[i]];
        }

        _maskColor = color;
        DrawText(block, index, new LineItem(text, style), offset, block.Lines[parent].Rect.Offset);
        _maskColor = null;
    }

    // The parts of the document on several printed pages, as if these were a single one. The area is the visible one, or null if it is not known.
    public static DisplayList PaintPages(SvgScene shapes, List<PaintLayer> pages, PhysicalRect? area = null)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, new DisplayListBuilder(shapes.Limits)) { _tables = { PageArea = area } };
        painter.DrawPages(pages);
        return painter._list.Build();
    }

    // Draws everything around the content of a printed page: the backgrounds of the paper and of the document, the border of the page, and the
    // boxes in its margins. The rectangle is the place for the background of the document in the coordinates of its content, or null if the document
    // element does not have a box.
    public static void PaintPageBox(DisplayListBuilder list, SvgScene shapes, PageFragment page, PhysicalRect? rootRect)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, list);
        var isVisible = page.Border.Style.Text.Visibility is CssValueKeyword.Visible;
        list.Save();
        list.Transform(page.CreateBorderTransform());
        if (isVisible)
        {
            painter.DrawPaper(page, rootRect);
        }

        list.Restore();

        // The boxes in the margins can be behind the page.
        var pageIndex = FindIndex(page.Border.Style);
        painter.DrawMarginBoxes(page, int.MinValue, pageIndex);
        list.Save();
        list.Transform(page.CreateBorderTransform());
        if (isVisible)
        {
            painter.DrawPageBox(page, rootRect);
        }

        list.Restore();
        painter.DrawMarginBoxes(page, pageIndex, int.MaxValue);
        if (OutlinePainter.IsVisible(page.Border.Style))
        {
            list.Save();
            list.Transform(page.CreateBorderTransform());
            OutlinePainter.Draw(list, page.Border.Style, [new PhysicalRect(default, page.Border.Size)]);
            list.Restore();
        }
    }

    // Draws the HTML inside of an SVG image. The caller applies the transformation and the effects of the element.
    public static void PaintForeignObject(DisplayListBuilder list, SvgScene shapes, SvgForeignObject element)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, list);
        list.Save();
        list.Transform(element.BoxTransform);
        var area = BoxParts.CreateArea(element.Box, new PhysicalRect(element.Offset, element.Box.Size));
        var effects = painter._shapes.Effects;
        var hasBackdrop = effects.BeginBackdrop(new BoxEffectTarget(element.Element, element.Style, area, null));
        painter.DrawBoxLayer(new PaintLayer(element.Box, element.Offset, null, null));
        if (hasBackdrop)
        {
            effects.EndBackdropContent();
            effects.EndBackdrop();
        }

        list.IsolateBlending();
        list.Restore();
    }

    private static Dictionary<TextDecoration, DecoratingBox> CreateDecoratingBoxes()
    {
        return new Dictionary<TextDecoration, DecoratingBox>(ReferenceEqualityComparer.Instance);
    }

    // The background of the root element fills the page, or that of the body if the root element does not have one.
    private static Element? FindPageBackground(Document document)
    {
        if (document.DocumentElement is not { RenderingData: ElementStyle rootStyle } root)
        {
            return null;
        }

        return !BackgroundLayer.HasBackground(rootStyle.Style)
            && PropagatedStyles.FindBody(document) is { RenderingData: ElementStyle { Style.Box.Display: { IsNone: false, IsContents: false } } } body
            ? body
            : root;
    }

    // The usual color behind everything. A document with a dark design relies on a dark one.
    private static PaintColor FindPaperColor(Document document)
    {
        const uint White = 0xFFFFFFFF;
        const uint Dark = 0xFF121212;
        var isDark = document.DocumentElement?.RenderingData is ElementStyle { Style.IsDark: true };
        var color = isDark
            ? Dark
            : White;
        return PaintColor.Create(CssColor.CreateFromBytes(color));
    }

    private void DrawPageBackground(BoxFragment page, PhysicalRect pageRect)
    {
        if (_pageBackground?.RenderingData is not ElementStyle { Style: var style } || page.Children.IsEmpty)
        {
            return;
        }

        // The images relate to the root element, even if the background is that of the body.
        var root = page.Children[0];
        if (root.Fragment.Node is LayoutReplaced && root.Fragment.Node.Source != _pageBackground)
        {
            // An image replaces the root element, so the body is not visible.
            return;
        }

        var rootRect = new PhysicalRect(root.Offset, root.Fragment.Size);
        var area = new BackgroundArea(pageRect, rootRect, default, default, BoxSides.All, BackgroundAreaKind.Document);
        _backgrounds.Draw(style, page.Style, area);
    }

    // The property "z-index" always has an effect in the margins of a page.
    private static int FindIndex(ComputedStyle style)
    {
        return style.Box.ZIndex.IsAuto
            ? 0
            : (int)style.Box.ZIndex.Number;
    }

    // Draws the boxes in the margins of a page whose index is in this range. The range does not include its end.
    private void DrawMarginBoxes(PageFragment page, int start, int end)
    {
        foreach (var box in page.MarginBoxes.OrderBy(static box => FindIndex(box.Fragment.Style)))
        {
            var index = FindIndex(box.Fragment.Style);
            if (index >= start && index < end)
            {
                DrawBoxLayer(new PaintLayer(box.Fragment, box.Offset, null, null));
            }
        }
    }

    // The background in the rules for the page itself also fills the margins.
    private void DrawPaper(PageFragment page, PhysicalRect? rootRect)
    {
        var border = page.Border;
        if (BackgroundLayer.HasBackground(border.Style))
        {
            var imageRect = new PhysicalRect(default, rootRect?.Size ?? page.Content.Size);
            var area = new BackgroundArea(page.PaperRect, imageRect, border.Borders, border.Padding, BoxSides.All, BackgroundAreaKind.Paper);
            _backgrounds.Draw(border.Style, border.Style, area);
        }
    }

    // Draws the border of a page, and the background of the document inside of it.
    private void DrawPageBox(PageFragment page, PhysicalRect? rootRect)
    {
        var border = page.Border;
        var rect = new PhysicalRect(default, border.Size);
        _boxes.Draw(border.Style, new BackgroundArea(rect, border.Borders, border.Padding), false, true, null, DrawDocumentBackground);

        void DrawDocumentBackground()
        {
            if (rootRect is { } imageRect && _pageBackground?.RenderingData is ElementStyle { Style: var style })
            {
                var area = new BackgroundArea(rect, imageRect, border.Borders, border.Padding, BoxSides.All, BackgroundAreaKind.Document);
                var headerEnd = FindHeaderEnd(page.Content);
                if (headerEnd == LayoutUnit.Zero)
                {
                    _backgrounds.Draw(style, border.Style, area);
                    return;
                }

                // Behind the header, the color would shine through at the edges, because they can be between two pixels.
                var start = border.Borders.Top + border.Padding.Top + headerEnd;
                var size = new PhysicalSize(border.Size.Width, LayoutUnit.Max(border.Size.Height - start, LayoutUnit.Zero));
                _list.Save();
                _list.Clip(PaintRect.FromExactRect(new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, start), size)));
                _backgrounds.Draw(style, border.Style, area);
                _list.Restore();
            }
        }
    }

    // The height of the header on a page, which the application has put above the document. It is zero for vertical text.
    private static LayoutUnit FindHeaderEnd(BoxFragment content)
    {
        var end = LayoutUnit.Zero;
        if (content.Node.Tree.Header is not { } header || !content.Style.Direction.IsHorizontal)
        {
            return end;
        }

        foreach (var child in content.Children)
        {
            if (child.Fragment.Node.Tree == header)
            {
                end = LayoutUnit.Max(end, child.Offset.Top + child.Fragment.Size.Height);
            }
        }

        return end;
    }

    // Draws the whole document, or the parts of it that are visible on a printed page.
    private void DrawPages(List<PaintLayer> pages)
    {
        var children = _layers.Collect(pages);
        DrawChildren(children, true);
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            foreach (var page in pages)
            {
                DrawOwnContent(page.Box, page.Offset, phase);
                DrawContent(page.Box, page.Offset, phase);
            }
        }

        DrawChildren(children, false);
    }

    // Draws a box together with everything that belongs to it, on top of what is there already.
    private void DrawLayer(PaintLayer layer)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (layer.Kind is PaintLayerKind.Scrollbars)
        {
            DrawScrollbars(layer);
            return;
        }

        _layers.SeparateClips(layer);
        var outerPlane = _plane;
        var outerRecorder = _recorder;
        var isTransformed = _backgrounds.IsTransformed;
        _backgrounds.IsTransformed |= layer.Node is LayoutBox
            && (StackingRules.HasTransform(layer.Node.Style) || WillChange.ContainsTransform(layer.Node.Style));
        if (outerRecorder is not null
            && layer.Clips is null
            && EnterLayer(outerPlane, layer) is { IsInSharedSpace: true, HasOwnPlane: true } spacePlane)
        {
            var outerMatrix = outerRecorder.Matrix;
            outerRecorder.ChangePlane(spacePlane.Matrix);
            DrawOnPlane(layer, spacePlane);
            outerRecorder.ChangePlane(outerMatrix);
        }
        else
        {
            // The box is a picture on the plane of the current layer.
            var plane = EnterLayer(outerPlane.StartFromPlane(), layer);
            _list.Save();
            layer.Clips?.AddTo(_list);
            if (plane.SharesSpace)
            {
                var recorder = new PlaneRecorder(_list, plane.Matrix);
                _recorder = recorder;
                DrawOnPlane(layer, plane);
                recorder.Finish(_scene.Limits.MaximumPlaneCount);
            }
            else
            {
                _list.Transform(plane.FlatMatrix);
                DrawOnPlane(layer, plane);
            }

            _list.Restore();
        }

        _plane = outerPlane;
        _recorder = outerRecorder;
        _backgrounds.IsTransformed = isTransformed;
    }

    // Draws the scroll bars that are above the content of their box.
    private void DrawScrollbars(PaintLayer layer)
    {
        if (_maskColor is not null || _scene.Paper.IsPaper || layer.Node.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        _list.Save();
        layer.Clips?.AddTo(_list);
        _scrollbars.Draw(layer.Box, layer.Offset);
        _list.Restore();
    }

    private static PlaneTransform EnterLayer(PlaneTransform outerPlane, PaintLayer layer)
    {
        return layer.Kind is PaintLayerKind.Box
            ? outerPlane.Enter(layer.Box, layer.Offset)
            : outerPlane.Enter(layer.Node);
    }

    // Draws a box after its place in space is known. If the box shares its space, it does not have any effects, and its children can change to other
    // planes.
    private void DrawOnPlane(PaintLayer layer, PlaneTransform plane)
    {
        // An invisible box must not count for the size of a filter around it.
        if (plane.IsSingular || layer.Node.Style.Effect.Opacity <= 0)
        {
            return;
        }

        if (plane.SharesSpace)
        {
            _plane = plane;
            DrawContent(layer, plane.IsHidden);
            return;
        }

        _plane = plane.StartFromPlane();
        _recorder = null;
        _list.Save();

        // The property "clip" cuts the finished picture, for example the shadow of a filter.
        if (layer.Kind is PaintLayerKind.Box && BoxClips.FindClip(layer.Box, layer.Offset) is { } clip)
        {
            _list.Clip(clip);
        }

        var effects = layer.IsStackingContext
            ? BeginEffects(layer)
            : null;
        if (_rootBackground is { } drawBackground && layer.Node is LayoutBox { IsDocumentElement: true })
        {
            // The background fills the page, wherever the root element is.
            _rootBackground = null;
            if (Matrix4x4.Invert(plane.FlatMatrix, out var inverse))
            {
                _list.Save();
                _list.Transform(inverse);
                drawBackground();
                _list.Restore();
            }
        }

        DrawContent(layer, plane.IsHidden);
        if (effects is not null)
        {
            _shapes.Effects.End(effects);
        }

        _list.Restore();
    }

    // Even if the box is hidden because of its back, the boxes in it can be visible.
    private void DrawContent(PaintLayer layer, bool isHidden)
    {
        var children = layer.IsStackingContext
            ? _layers.Collect(layer)
            : [];
        if (!isHidden && layer.Kind is PaintLayerKind.Box)
        {
            BeginContent(layer);
            DrawDecoration(layer.Box, layer.Offset);
            EndContent(layer);
        }

        DrawChildren(children, true);
        if (!isHidden && layer.Kind is not PaintLayerKind.EmptyElement)
        {
            BeginContent(layer);
            if (layer.LineParts is { } lineParts)
            {
                // A block between two lines is below the backgrounds of these lines, and its text is above all backgrounds.
                foreach (var phase in Enum.GetValues<PaintPhase>())
                {
                    foreach (var index in lineParts)
                    {
                        FindDecoratingBoxes(layer.Box, index);
                        DrawInlineBox(layer.Box, layer.Offset, index, phase);
                    }
                }
            }
            else
            {
                DrawAllPhases(layer.Box, layer.Offset);
            }

            EndContent(layer);
        }

        DrawChildren(children, false);
    }

    private void BeginContent(PaintLayer layer)
    {
        if (layer.ContentClips is { } clips)
        {
            _list.Save();
            clips.AddTo(_list);
        }
    }

    private void EndContent(PaintLayer layer)
    {
        if (layer.ContentClips is not null)
        {
            _list.Restore();
        }
    }

    // Draws a box with all layers in it. The caller applies its own effects.
    private void DrawBoxLayer(PaintLayer layer)
    {
        var children = _layers.Collect(layer);
        DrawDecoration(layer.Box, layer.Offset);
        DrawChildren(children, true);
        DrawAllPhases(layer.Box, layer.Offset);
        DrawChildren(children, false);
    }

    private void DrawChildren(List<PaintLayer> children, bool isBelow)
    {
        var i = 0;
        while (i < children.Count)
        {
            var count = CountParts(children, i);
            if (children[i].Index < 0 == isBelow)
            {
                if (count == 1)
                {
                    DrawLayer(children[i]);
                }
                else
                {
                    DrawParts(children.GetRange(i, count));
                }
            }

            i += count;
        }
    }

    // How many of the layers are parts of the same box on different pages. The parts of an effect stay separate.
    private static int CountParts(List<PaintLayer> layers, int start)
    {
        if (layers[start].Kind is not PaintLayerKind.Box)
        {
            return 1;
        }

        var node = layers[start].Node;
        var end = start + 1;
        while (end < layers.Count && layers[end].Kind is PaintLayerKind.Box && layers[end].Node == node)
        {
            end++;
        }

        return end > start + 1 && StackingRules.HasEffect(node)
            ? 1
            : end - start;
    }

    // Draws a box on several pages. Content that hangs over from one page is not below the background on the next one.
    private void DrawParts(List<PaintLayer> parts)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var children = parts[0].IsStackingContext
            ? _layers.Collect(parts)
            : [];
        foreach (var part in parts)
        {
            BeginPart(part);
            DrawDecoration(part.Box, part.Offset);
            _list.Restore();
        }

        DrawChildren(children, true);
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            foreach (var part in parts)
            {
                BeginPart(part);
                DrawOwnContent(part.Box, part.Offset, phase);
                DrawContent(part.Box, part.Offset, phase);
                _list.Restore();
            }
        }

        DrawChildren(children, false);
    }

    private void BeginPart(PaintLayer part)
    {
        _list.Save();
        part.Clips?.AddTo(_list);
        if (BoxClips.FindClip(part.Box, part.Offset) is { } clip)
        {
            _list.Clip(clip);
        }
    }

    // The result is null if the layer does not belong to an element. The background of the page is behind the root element, and colors in it mix with this
    // background.
    private EffectScope? BeginEffects(PaintLayer layer)
    {
        var isPlainRoot = layer.Node is LayoutBox { IsDocumentElement: true } && !StackingRules.HasEffect(layer.Node);
        if (isPlainRoot || layer.Node.Source is not Element element)
        {
            return null;
        }

        var style = layer.Node.Style;
        var box = layer.Box;
        if (layer.LineParts is { } lineParts)
        {
            var areas = lineParts.Select(index => FindLineArea(box, layer.Offset, index)).ToImmutableArray();
            return _shapes.Effects.Begin(new BoxEffectTarget(element, style, areas, box, layer.Offset));
        }

        if (layer.Kind is PaintLayerKind.EmptyElement)
        {
            var emptyArea = new BackgroundArea(new PhysicalRect(layer.Offset, default), default, default);
            return _shapes.Effects.Begin(new BoxEffectTarget(element, style, [emptyArea], box, layer.Offset));
        }

        var rect = new PhysicalRect(layer.Offset, box.Size);
        return _shapes.Effects.Begin(new BoxEffectTarget(element, style, BoxParts.CreateArea(box, rect), box));
    }

    private void DrawAllPhases(BoxFragment box, PhysicalOffset offset)
    {
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            DrawOwnContent(box, offset, phase);
            DrawContent(box, offset, phase);
        }
    }

    // Draws a box as if it were a stacking context, for example a floating box.
    private void DrawCompletely(BoxFragment box, PhysicalOffset offset)
    {
        DrawDecoration(box, offset);
        DrawAllPhases(box, offset);
    }

    private void DrawContent(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var clip = BoxClips.FindOverflowClip(box, offset);
        if (clip is { } shape)
        {
            _list.Save();
            _list.Clip(shape);
        }

        foreach (var child in box.Children)
        {
            DrawChild(child.Fragment, offset + child.Offset, phase);
        }

        if (box.Formula is not { ReplacesText: true })
        {
            DrawItems(box, offset, default, 0, box.Lines.Length, phase);
        }

        // As in Chrome, a hidden table hides the borders of all its cells, even if one of the cells is visible.
        if (phase is PaintPhase.BlockBackgrounds && box.Style.Text.Visibility is CssValueKeyword.Visible)
        {
            _tables.DrawSharedBorders(box, offset);
        }

        if (clip is not null)
        {
            _list.Restore();
        }
    }

    private void DrawChild(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if (box.IsHidden || (_maskColor is null && StackingRules.IsLayer(box.Node)))
        {
            return;
        }

        if (box.Node.IsFloating)
        {
            if (phase is PaintPhase.Floats)
            {
                DrawCompletely(box, offset);
            }

            return;
        }

        if (StackingRules.IsAtomic(box))
        {
            if (phase is PaintPhase.Foreground)
            {
                DrawCompletely(box, offset);
            }

            return;
        }

        if (phase is PaintPhase.BlockBackgrounds)
        {
            DrawDecoration(box, offset);
        }

        DrawOwnContent(box, offset, phase);
        DrawContent(box, offset, phase);
    }

    // The image of the box, or the line around it
    private void DrawOwnContent(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if (_maskColor is not null)
        {
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        if (box.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            // Shapes in a hidden image can be visible.
            if (phase is PaintPhase.Foreground && box.Node.Source is SvgRootElement hiddenSvg)
            {
                DrawShapes(hiddenSvg, box, rect);
            }

            return;
        }

        if (phase is PaintPhase.Foreground && _scene.Paper.IsPaper)
        {
            PageLinks.AddBox(_list, box, offset);
        }

        if (phase is PaintPhase.Foreground && box.Node.Source is SvgRootElement svg)
        {
            DrawShapes(svg, box, rect);
        }
        else if (phase is PaintPhase.Foreground && box.Node is LayoutReplaced replaced)
        {
            ImagePainter.Draw(_list, replaced, box, rect);
        }
        else if (phase is PaintPhase.Foreground && box.Formula is { } formula)
        {
            FormulaPainter.Draw(_list, formula, offset, _scene.Paper.AdjustText(box.Style, PaintColor.Create(box.Style.TextColor)));
        }
        else if (phase is PaintPhase.Outlines)
        {
            if (OutlinePainter.IsVisible(box.Style))
            {
                OutlinePainter.Draw(_list, box.Style, OutlineCollector.Find(box, offset));
            }

            DrawAreaRing(box, rect);
        }
    }

    // A part of an image map does not have a box of its own, so its image displays the focus.
    private void DrawAreaRing(BoxFragment box, PhysicalRect rect)
    {
        var document = _tree.Document;
        if (box.Node.Source is not ImageElement image
            || document is not { HasFocus: true, FocusTarget: AreaElement area }
            || ImageMaps.FindMap(image)?.Contains(area) is not true)
        {
            return;
        }

        var style = _scene.Styles.GetStyle(area).Style;
        if (style.Border.OutlineStyle is CssValueKeyword.Auto && ImageMaps.CreatePath(area, rect, box.Style.EffectiveZoom) is { } path)
        {
            _list.Save();
            _list.Clip(PaintRect.Snap(rect.Shrink(box.Borders + box.Padding)));
            FocusRingPainter.Draw(_list, style, path);
            _list.Restore();
        }
    }

    // Draws an SVG image into its box. It starts at a whole pixel of the screen.
    private void DrawShapes(SvgRootElement element, BoxFragment box, PhysicalRect rect)
    {
        var padding = box.Borders + box.Padding;
        var content = PaintRect.Snap(rect.Shrink(padding));
        var clip = ClipMargin.EndsAtContent(box)
            ? BorderShapes.FindContentShape(box.Style, rect, padding) ?? new RoundedRect(content)
            : BoxClips.FindOverflowClip(box, rect.Offset);
        _list.Save();
        if (clip is { } shape)
        {
            _list.Clip(shape);
        }

        if (box.Node is LayoutBox { IsDocumentElement: true } && !rect.IsEmpty)
        {
            // The drawing in a file fills all pixels of its box, even if the size of the box is not a whole number.
            var pixels = PaintRect.Snap(rect);
            var scale = pixels.Size / PaintRect.FromExactRect(rect).Size;
            if (scale != Vector2.One)
            {
                _list.Transform(Matrix3x2.CreateScale(scale, pixels.TopLeft));
            }
        }

        _shapes.DrawRoot(element, content.TopLeft);
        _list.Restore();
    }

    // Draws the shadows, the background and the border of a box.
    private void DrawDecoration(BoxFragment box, PhysicalOffset offset)
    {
        if (_maskColor is not null)
        {
            return;
        }

        switch (box.Node)
        {
            case LayoutTable:
                _tables.DrawTable(box, offset);
                return;
            case LayoutTableSection:
            case LayoutTableRow:
                _tables.DrawPart(box, offset);
                return;
            default:
                break;
        }

        var style = box.Style;
        if (style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        if (style.HasBoxDecoration)
        {
            DrawVisibleDecoration(box, offset);
        }

        if (box.Gaps is { } gaps && gaps.CellCount <= _scene.Limits.MaximumRuledCellCount)
        {
            GapRulePainter.Draw(_list, box, gaps, offset);
        }

        if (!_scene.Paper.IsPaper && !ScrollbarPainter.AreOnTop(box))
        {
            _scrollbars.Draw(box, offset);
        }
    }

    private void DrawVisibleDecoration(BoxFragment box, PhysicalOffset offset)
    {
        var style = box.Style;
        var hasBorder = true;
        PhysicalStrut? sharedBorders = null;
        if (box.Node is LayoutTableCell cell)
        {
            if (box.IsHidden)
            {
                return;
            }

            if (cell.HasSharedBorders)
            {
                hasBorder = false;
                sharedBorders = box.Borders;
            }
        }

        var hasBackground = box.Node.Source is null || box.Node.Source != _pageBackground || box.Node.PseudoElement is not null;
        var boxRect = new PhysicalRect(offset, box.Size);
        var area = BoxParts.CreateArea(box, boxRect);
        if (box.Scroll is { } scroll && BoxClips.FindOverflowClip(box, offset) is { } scrollClip)
        {
            area = area.WithScrolledContent(scroll.ContentArea.Move(offset - scroll.Position).Expand(box.Borders), scrollClip);
        }

        if (TablePainter.FindBackgroundClip(box, boxRect) is { } clip)
        {
            _list.Save();
            _list.Clip(clip);
            _boxes.Draw(style, area, hasBackground, hasBorder, () => DrawTextMask(box, offset), sharedBorders: sharedBorders);
            _list.Restore();
            return;
        }

        if (style.Rare.ControlAppearance is not ControlAppearance.None)
        {
            _boxes.DrawControl(box, area);
            return;
        }

        if (box.Node is LayoutFieldset)
        {
            var border = FieldsetBorder.Create(box, offset);
            var borderArea = BoxParts.CreateArea(box, border.Rect);
            _boxes.Draw(style, borderArea, hasBackground, hasBorder, () => DrawTextMask(box, offset), null, border.Gap);
            return;
        }

        _boxes.Draw(style, area, hasBackground, hasBorder, () => DrawTextMask(box, offset), sharedBorders: sharedBorders);
    }

    // Draws only the letters in a box, for a background that is visible in them.
    private void DrawTextMask(BoxFragment box, PhysicalOffset offset)
    {
        var previousColor = _maskColor;
        _maskColor = PaintColor.Black;
        DrawAllPhases(box, offset);
        _maskColor = previousColor;
    }

    // Draws a range of the lines of a block. The parent is the line or the inline element around the items.
    private void DrawItems(BoxFragment block, PhysicalOffset offset, PhysicalOffset parentOffset, int start, int end, PaintPhase phase)
    {
        var i = start;
        while (i < end)
        {
            var item = block.Lines[i];
            if (item.IsHidden)
            {
                i += item.DescendantCount + 1;
                continue;
            }

            switch (item.Kind)
            {
                case LineItemKind.Line:
                    StartLine(item);
                    if (item is { HasOwnStyle: true, IsEmptyLine: false } && phase is PaintPhase.Foreground && _maskColor is null)
                    {
                        DrawLineBackground(item, offset);
                    }

                    DrawItems(block, offset, item.Rect.Offset, i + 1, i + 1 + item.DescendantCount, phase);
                    break;
                case LineItemKind.Annotation:
                    DrawItems(block, offset, parentOffset, i + 1, i + 1 + item.DescendantCount, phase);
                    break;
                case LineItemKind.Text:
                case LineItemKind.GeneratedText:
                    if (phase is PaintPhase.Foreground)
                    {
                        DrawText(block, i, item, offset, parentOffset);
                    }

                    break;
                case LineItemKind.Box when item.Box!.IsInlineBox:
                    if (_maskColor is not null || !StackingRules.IsLayer(item.Node))
                    {
                        DrawInlineBox(block, offset, i, phase);
                    }

                    break;
                case LineItemKind.Box:
                    // The box has lines of its own, and the rest of this line still needs the current elements.
                    var decoratingBoxes = _decoratingBoxes;
                    _decoratingBoxes = CreateDecoratingBoxes();
                    DrawChild(item.Box!, offset + item.Rect.Offset, phase);
                    _decoratingBoxes = decoratingBoxes;
                    if (phase is PaintPhase.Foreground && _maskColor is null && item.Node is LayoutBlock { IsCombinedText: true })
                    {
                        _texts.DrawCombinedDecorations(item.Node.Parent!.Style, item.Rect.Move(offset));
                    }

                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }

            i += item.DescendantCount + 1;
        }
    }

    // The background of "::first-line". It covers the height of the letters, as if an inline element was around the whole line.
    private void DrawLineBackground(LineItem line, PhysicalOffset offset)
    {
        var style = line.Style;
        if (style.Text.Visibility is not CssValueKeyword.Visible || !BackgroundLayer.HasBackground(style))
        {
            return;
        }

        var metrics = _fonts.GetMetrics(style).GetLineMetrics(style.HasCentralBaseline);
        var size = line.Rect.Size;
        var rect = style.Direction.IsHorizontal
            ? new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, line.Baseline - metrics.Ascent), new PhysicalSize(size.Width, metrics.Height))
            : new PhysicalRect(new PhysicalOffset(size.Width - line.Baseline - metrics.Descent, LayoutUnit.Zero), new PhysicalSize(metrics.Height, size.Height));
        _backgrounds.Draw(style, style, new BackgroundArea(rect.Move(line.Rect.Offset + offset), default, default));
    }

    // The part of an inline element in one line, with its content
    private void DrawInlineBox(BoxFragment block, PhysicalOffset offset, int index, PaintPhase phase)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var item = block.Lines[index];
        var box = item.Box!;
        if (phase is PaintPhase.Foreground)
        {
            AddDecoratingBoxes(item);
            DrawInlineDecoration(block, offset, index);
            if (_scene.Paper.IsPaper && _maskColor is null && OutlineCollector.IsFirstPart(block, index))
            {
                PageLinks.AddInline(_list, block, offset, index);
            }
        }
        else if (phase is PaintPhase.Outlines && _maskColor is null && OutlinePainter.IsVisible(item.Style) && OutlineCollector.IsFirstPart(block, index))
        {
            OutlinePainter.Draw(_list, item.Style, OutlineCollector.FindInLines(block, offset, item.Node));
        }

        DrawItems(block, offset, item.Rect.Offset, index + 1, index + 1 + item.DescendantCount, phase);
    }

    // The side of the screen where a line of Latin text starts
    private static BoxSides FindLineStart(CssValueKeyword writingMode)
    {
        return writingMode switch
        {
            CssValueKeyword.HorizontalTb => BoxSides.Left,
            CssValueKeyword.VerticalRl => BoxSides.Top,
            CssValueKeyword.VerticalLr => BoxSides.Top,
            CssValueKeyword.SidewaysRl => BoxSides.Top,
            CssValueKeyword.SidewaysLr => BoxSides.Bottom,
            _ => throw new ArgumentOutOfRangeException(nameof(writingMode), writingMode, "The direction of the lines is not defined."),
        };
    }

    private static BoxSides FindLineEnd(CssValueKeyword writingMode)
    {
        return FindLineStart(writingMode) switch
        {
            BoxSides.Left => BoxSides.Right,
            BoxSides.Top => BoxSides.Bottom,
            BoxSides.Bottom => BoxSides.Top,
            _ => throw new ArgumentOutOfRangeException(nameof(writingMode), writingMode, "The direction of the lines is not defined."),
        };
    }

    private void DrawInlineDecoration(BoxFragment block, PhysicalOffset offset, int index)
    {
        var item = block.Lines[index];
        var box = item.Box!;
        var style = item.Style;
        if (_maskColor is not null || box.HasOnlyBlock || style.Text.Visibility is not CssValueKeyword.Visible || !style.HasBoxDecoration)
        {
            return;
        }

        _boxes.Draw(style, FindLineArea(block, offset, index), true, true, () => DrawInlineMask(block, offset, index));
    }

    // The place of the part of an inline element in one line
    private BackgroundArea FindLineArea(BoxFragment block, PhysicalOffset offset, int index)
    {
        var item = block.Lines[index];
        var box = item.Box!;
        var style = item.Style;
        var sides = BoxSides.All;
        if (!box.HasLeftEdge)
        {
            sides &= ~FindLineStart(style.Text.WritingMode);
        }

        if (!box.HasRightEdge)
        {
            sides &= ~FindLineEnd(style.Text.WritingMode);
        }

        var rect = item.Rect.Move(offset);
        var isAlone = sides is BoxSides.All || style.Border.BoxDecorationBreak is CssValueKeyword.Clone;
        return isAlone
            ? new BackgroundArea(rect, box.Borders, box.Padding, sides)
            : new BackgroundArea(rect, FindStrip(block, index, rect), box.Borders, box.Padding, sides, BackgroundAreaKind.LinePart);
    }

    private void DrawInlineMask(BoxFragment block, PhysicalOffset offset, int index)
    {
        var previousColor = _maskColor;
        _maskColor = PaintColor.Black;
        var item = block.Lines[index];
        DrawItems(block, offset, item.Rect.Offset, index + 1, index + 1 + item.DescendantCount, PaintPhase.Foreground);
        _maskColor = previousColor;
    }

    private PhysicalRect FindStrip(BoxFragment block, int index, PhysicalRect rect)
    {
        if (!_strips.TryGetValue(block, out var strips))
        {
            strips = new InlineStrips(block);
            _strips.Add(block, strips);
        }

        return strips.Find(index, rect);
    }

    // The direction of the lines is that of the block, even if an element with "display: contents" has another one.
    private void DrawText(BoxFragment block, int index, LineItem item, PhysicalOffset offset, PhysicalOffset parentOffset)
    {
        AddDecoratingBoxes(item.Style, item.Rect.Offset);
        var decorations = item.Style.Text.Decorations;
        var boxes = decorations.IsEmpty
            ? []
            : new DecoratingBox[decorations.Length];
        for (var i = 0; i < boxes.Length; i++)
        {
            boxes[i] = _decoratingBoxes[decorations[i]];
        }

        if (DecorationSeries.IsNecessary(decorations))
        {
            if (!_decorationSeries.TryGetValue(block, out var series))
            {
                series = DecorationSeries.Create(block);
                _decorationSeries.Add(block, series);
            }

            for (var i = 0; i < boxes.Length; i++)
            {
                boxes[i] = new DecoratingBox(boxes[i], series.FindPart(index, i));
            }
        }

        var layoutBlock = (LayoutBlock)block.Node;
        var text = layoutBlock.InlineContent.Text;
        if (!layoutBlock.IsCombinedText)
        {
            _texts.Draw(item, block.Style.Direction, offset, parentOffset.Top, boxes, text, _maskColor);
            return;
        }

        // For narrow glyphs, Chrome slants the text around another place.
        var left = offset.Left.ToSingle();
        if (item.Shape is { Parts: [{ Run.WidthScale: < 1 and var scale }, ..] })
        {
            left += item.Rect.Left.ToSingle() / scale;
        }

        _list.Save();
        _list.Transform(_texts.FindCombinedTransform(block.Style, left));
        _texts.Draw(item, block.Style.Direction, offset, parentOffset.Top, boxes, text, _maskColor);
        _list.Restore();
    }

    // The lines of the block itself relate to an anonymous element around the whole line.
    private void StartLine(LineItem line)
    {
        _decoratingBoxes.Clear();
        if (!line.Style.Text.Decorations.IsEmpty)
        {
            var ascent = _fonts.GetMetrics(line.Style).Ascent;
            AddDecoratingBoxes(line.Style, new PhysicalOffset(line.Rect.Left, line.Rect.Top + line.Baseline - ascent));
        }
    }

    // The lines start at the upper left corner of the text, even if the property "text-box-trim" makes the box around the text smaller.
    private void AddDecoratingBoxes(LineItem item)
    {
        var offset = item.Rect.Offset;
        if (item.Box is { } box)
        {
            var left = box.Borders.Left + box.Padding.Left;
            var top = box.Borders.Top + box.Padding.Top;
            var distance = _fonts.GetMetrics(item.Style).GetTrimmedDistance(item.Style);
            offset += item.Style.Direction.IsHorizontal
                ? new PhysicalOffset(left, top - distance)
                : new PhysicalOffset(left - distance, top);
        }

        AddDecoratingBoxes(item.Style, offset);
    }

    // The first box or text in a line that has a decoration defines the place of the line for all others.
    private void AddDecoratingBoxes(ComputedStyle style, PhysicalOffset offset)
    {
        foreach (var decoration in style.Text.Decorations)
        {
            if (!_decoratingBoxes.ContainsKey(decoration))
            {
                _decoratingBoxes.Add(decoration, new DecoratingBox(offset, style, _fonts));
            }
        }
    }

    // The number of the line that contains an item
    private static int FindLine(BoxFragment block, int index)
    {
        var line = index;
        while (block.Lines[line].Kind is not LineItemKind.Line)
        {
            line--;
        }

        return line;
    }

    // Repeats the steps of a line before an inline element, because the element is drawn separately.
    private void FindDecoratingBoxes(BoxFragment block, int index)
    {
        var start = FindLine(block, index);
        StartLine(block.Lines[start]);
        for (var i = start + 1; i < index; i++)
        {
            var item = block.Lines[i];
            if (item.Box is null or { IsInlineBox: true })
            {
                AddDecoratingBoxes(item);
            }
        }
    }
}
