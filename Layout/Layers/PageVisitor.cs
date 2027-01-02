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
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Inline;
using HyperText.Layout.Links;
using HyperText.Layout.Outlines;
using HyperText.Layout.Planes;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Layers;

// Goes through everything that is visible on a page, from the lowest to the highest. This is the
// order of the standard "CSS 2", appendix E. Derived classes add each part to a drawing or to a
// list of places.
internal abstract partial class PageVisitor
{
    // With fewer children, going through them again is as fast as looking for their results.
    private const int StoredSiblingCount = 8;

    private readonly LayerCollector _layers = new();

    // The page whose background belongs to the effects of the root element, or null if the
    // background is complete
    private BoxFragment? _pageWithBackground;

    // The plane of the current layer, and all planes in the same space, or null if the layer does
    // not share its space
    private PlaneTransform _plane = PlaneTransform.Container;
    private PlaneRecorder? _recorder;

    protected LayoutTree Tree { get; }

    protected FontProvider Fonts => Tree.Fonts;

    // The element whose background fills the whole page
    protected Element? PageBackground { get; }

    // Whether only the letters of a box count, because they are a mask for its background.
    protected virtual bool IsTextMask => false;

    // Whether something around the current box is transformed.
    protected virtual bool IsTransformed { get; set; }

    // The number of cells that a grid with rules can have. The time and the memory for them are
    // proportional to their number.
    protected abstract long MaximumRuledCellCount { get; }

    protected PageVisitor(LayoutTree tree)
    {
        Tree = tree;
        PageBackground = FindPageBackground(tree.Document);
    }

    // The next changes of the coordinates and the next clips only apply until the call of "Restore"
    // that belongs to this one.
    protected abstract void Save();

    protected abstract void Restore();

    protected abstract void Clip(PaintRect rect);

    protected abstract void Clip(BoxClip clip);

    protected abstract void Transform(Matrix4x4 matrix);

    // Starts a space in which boxes can cover each other because of their depth. The matrix is that
    // of the first plane.
    protected abstract PlaneRecorder StartSpace(Matrix4x4 matrix);

    // The effects of an element, such as its opacity, apply to everything until the end. A box has
    // one area, and an inline element has one for each line.
    protected abstract void BeginEffects(PaintLayer layer, Element element, ImmutableArray<BackgroundArea> areas);

    protected abstract void EndEffects();

    // The background of the root element or of the body, which fills the whole page. Its images
    // relate to the place of the root element.
    protected abstract void AddPageBackground(ComputedStyle style, BoxFragment page, FragmentLink root);

    protected abstract void AddBox(BoxDecoration decoration);

    // The shadows of a section or row, and its background in the cells
    protected abstract void AddTablePart(BoxFragment part, PhysicalOffset offset);

    protected abstract void AddColumnBackground(BoxFragment table, PhysicalOffset offset, TableColumnBox column);

    // The background of the style for the first line of a block
    protected abstract void AddLineBackground(BoxFragment block, LineItem line, BackgroundArea area);

    protected abstract void AddRule(LayoutNode node, PlacedRule rule);

    protected abstract void AddScrollbars(BoxFragment box, PhysicalOffset offset);

    protected abstract void AddImage(LayoutReplaced image, BoxFragment box, PhysicalRect rect);

    // The shapes of an "svg" element. The origin is the corner of its content.
    protected abstract void AddDrawing(SvgRootElement element, BoxFragment box, Vector2 origin);

    protected abstract void AddFormula(FormulaParts formula, BoxFragment box, PhysicalOffset offset);

    // The first rectangle is that of the box, or of the first line of an inline element.
    protected abstract void AddOutline(LayoutNode node, ComputedStyle style, List<PhysicalRect> rects);

    // The outline of a link in an image map that has the focus
    protected abstract void AddAreaOutline(AreaElement area, ComputedStyle style, PaintPath path);

    // The bullet of a list item, or the triangle beside a summary
    protected abstract void AddSymbol(LayoutText symbol, PhysicalRect rect);

    protected abstract void AddText(LineText text);

    // The lines and the emphasis mark beside combined characters
    protected abstract void AddCombinedText(LayoutNode node, TextPosition position);

    // Whether the derived class can keep the results of a box for the next page.
    protected virtual bool CanStoreBoxes => false;

    // Adds the results of an unchanged box from an earlier page. If the result is false, the caller
    // goes through the box, and then calls "StoreBox".
    protected virtual bool AddStoredBox(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        return false;
    }

    protected virtual void StoreBox(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
    }

    // The results depend on the place to which the user has scrolled the content of this box.
    protected virtual void AddScrollPosition(BoxFragment box)
    {
    }

    // The content of a visible box follows.
    protected virtual void StartForeground(BoxFragment box, PhysicalOffset offset)
    {
    }

    // The same for the first part of an inline element
    protected virtual void StartForeground(BoxFragment block, PhysicalOffset offset, int itemIndex)
    {
    }

    protected void Transform(Matrix3x2 matrix)
    {
        Transform(new Matrix4x4(matrix));
    }

    // Goes through the whole document. The fragment is the box of the window.
    protected void VisitDocument(BoxFragment page)
    {
        if (page is { Children: [var root, ..] } && StackingRules.HasGroupEffect(root.Fragment.Style) && !Tree.IsImage)
        {
            // An effect of the root element also applies to the background of the page.
            _pageWithBackground = page;
        }
        else
        {
            VisitPageBackground(page);
        }

        VisitPages([new PaintLayer(page, default, null, null)]);
    }

    // Goes through the whole document, or through the parts of it that are visible on a printed
    // page.
    protected void VisitPages(List<PaintLayer> pages)
    {
        var children = _layers.Collect(pages);
        VisitChildren(children, true);
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            foreach (var page in pages)
            {
                VisitOwnContent(page.Box, page.Offset, phase);
                VisitContent(page.Box, page.Offset, phase);
            }
        }

        VisitChildren(children, false);
    }

    // Goes through a box with all layers in it. The caller applies its own effects.
    protected void VisitBoxLayer(PaintLayer layer)
    {
        var children = _layers.Collect(layer);
        VisitDecoration(layer.Box, layer.Offset);
        VisitChildren(children, true);
        VisitAllPhases(layer.Box, layer.Offset);
        VisitChildren(children, false);
    }

    protected void VisitAllPhases(BoxFragment box, PhysicalOffset offset)
    {
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            VisitOwnContent(box, offset, phase);
            VisitContent(box, offset, phase);
        }
    }

    // Goes through the borders that the cells of a table share.
    protected virtual void VisitSharedBorders(BoxFragment table, PhysicalOffset offset)
    {
        foreach (var border in SharedBorderFinder.Find(table, offset))
        {
            AddRule(table.Node, border);
        }
    }

    // The background of the root element fills the page, or that of the body if the root element
    // does not have one.
    private static Element? FindPageBackground(Document document)
    {
        if (document.DocumentElement is not { RenderingData: ElementStyle rootStyle } root)
        {
            return null;
        }

        return !BackgroundImages.HasBackground(rootStyle.Style)
            && PropagatedStyles.FindBody(document) is { RenderingData: ElementStyle { Style.Box.Display: { IsNone: false, IsContents: false } } } body
            ? body
            : root;
    }

    private void VisitPageBackground(BoxFragment page)
    {
        if (PageBackground?.RenderingData is not ElementStyle { Style: var style } || page.Children.IsEmpty)
        {
            return;
        }

        // The images relate to the root element, even if the background is that of the body. If an
        // image replaces the root element, the body is not visible.
        var root = page.Children[0];
        if (root.Fragment.Node is not LayoutReplaced || root.Fragment.Node.Source == PageBackground)
        {
            AddPageBackground(style, page, root);
        }
    }

    // Adds all areas of the chain, from the outermost to the innermost.
    private void Clip(ClipChain? clips)
    {
        if (clips is not null)
        {
            Clip(clips.Parent);
            Clip(clips.Clip);
        }
    }

    // Goes through a box together with everything that belongs to it, on top of what is there
    // already.
    private void VisitLayer(PaintLayer layer)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (layer.Kind is PaintLayerKind.Scrollbars)
        {
            VisitScrollbars(layer);
            return;
        }

        _layers.SeparateClips(layer);
        var outerPlane = _plane;
        var outerRecorder = _recorder;
        var isTransformed = IsTransformed;
        IsTransformed |= layer.Node is LayoutBox
            && (StackingRules.HasTransform(layer.Node.Style) || WillChange.ContainsTransform(layer.Node.Style));
        if (outerRecorder is not null
            && layer.Clips is null
            && EnterLayer(outerPlane, layer) is { IsInSharedSpace: true, HasOwnPlane: true } spacePlane)
        {
            var outerMatrix = outerRecorder.Matrix;
            outerRecorder.ChangePlane(spacePlane.Matrix);
            VisitOnPlane(layer, spacePlane);
            outerRecorder.ChangePlane(outerMatrix);
        }
        else
        {
            // The box is a picture on the plane of the current layer.
            var plane = EnterLayer(outerPlane.StartFromPlane(), layer);
            Save();
            Clip(layer.Clips);
            if (plane.SharesSpace)
            {
                var recorder = StartSpace(plane.Matrix);
                _recorder = recorder;
                VisitOnPlane(layer, plane);
                recorder.Finish();
            }
            else
            {
                Transform(plane.FlatMatrix);
                VisitOnPlane(layer, plane);
            }

            Restore();
        }

        _plane = outerPlane;
        _recorder = outerRecorder;
        IsTransformed = isTransformed;
    }

    // Goes through the scroll bars that are above the content of their box.
    private void VisitScrollbars(PaintLayer layer)
    {
        if (IsTextMask || layer.Node.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        Save();
        Clip(layer.Clips);
        AddScrollbars(layer.Box, layer.Offset);
        Restore();
    }

    private static PlaneTransform EnterLayer(PlaneTransform outerPlane, PaintLayer layer)
    {
        return layer.Kind is PaintLayerKind.Box
            ? outerPlane.Enter(layer.Box, layer.Offset)
            : outerPlane.Enter(layer.Node);
    }

    // Goes through a box after its place in space is known. If the box shares its space, it does
    // not have any effects, and its children can change to other planes.
    private void VisitOnPlane(PaintLayer layer, PlaneTransform plane)
    {
        // An invisible box must not count for the size of a filter around it.
        if (plane.IsSingular || layer.Node.Style.Effect.Opacity <= 0)
        {
            return;
        }

        if (plane.SharesSpace)
        {
            _plane = plane;
            VisitContent(layer, plane.IsHidden);
            return;
        }

        _plane = plane.StartFromPlane();
        _recorder = null;
        Save();

        // The property "clip" cuts the finished picture, for example the shadow of a filter.
        if (layer.Kind is PaintLayerKind.Box && BoxClips.FindClip(layer.Box, layer.Offset) is { } clip)
        {
            Clip(clip);
        }

        var hasEffects = layer.IsStackingContext && BeginEffects(layer);
        if (_pageWithBackground is { } page && layer.Node is LayoutBox { IsDocumentElement: true })
        {
            // The background fills the page, wherever the root element is.
            _pageWithBackground = null;
            if (Matrix4x4.Invert(plane.FlatMatrix, out var inverse))
            {
                Save();
                Transform(inverse);
                VisitPageBackground(page);
                Restore();
            }
        }

        VisitContent(layer, plane.IsHidden);
        if (hasEffects)
        {
            EndEffects();
        }

        Restore();
    }

    // Even if the box is hidden because of its back, the boxes in it can be visible.
    private void VisitContent(PaintLayer layer, bool isHidden)
    {
        var children = layer.IsStackingContext
            ? _layers.Collect(layer)
            : [];
        if (!isHidden && layer.Kind is PaintLayerKind.Box)
        {
            BeginContent(layer);
            VisitDecoration(layer.Box, layer.Offset);
            EndContent(layer);
        }

        VisitChildren(children, true);
        if (!isHidden && layer.Kind is not PaintLayerKind.EmptyElement)
        {
            BeginContent(layer);
            if (layer.LineParts is { } lineParts)
            {
                // A block between two lines is below the backgrounds of these lines, and its text
                // is above all backgrounds.
                foreach (var phase in Enum.GetValues<PaintPhase>())
                {
                    foreach (var index in lineParts)
                    {
                        FindDecoratingBoxes(layer.Box, index);
                        VisitInlineBox(layer.Box, layer.Offset, index, phase);
                    }
                }
            }
            else
            {
                VisitAllPhases(layer.Box, layer.Offset);
            }

            EndContent(layer);
        }

        VisitChildren(children, false);
    }

    private void BeginContent(PaintLayer layer)
    {
        if (layer.ContentClips is { } clips)
        {
            Save();
            Clip(clips);
        }
    }

    private void EndContent(PaintLayer layer)
    {
        if (layer.ContentClips is not null)
        {
            Restore();
        }
    }

    private void VisitChildren(List<PaintLayer> children, bool isBelow)
    {
        var i = 0;
        while (i < children.Count)
        {
            var count = CountParts(children, i);
            if ((children[i].Index < 0) == isBelow)
            {
                if (count == 1)
                {
                    VisitLayer(children[i]);
                }
                else
                {
                    VisitParts(children.GetRange(i, count));
                }
            }

            i += count;
        }
    }

    // How many of the layers are parts of the same box on different pages. The parts of an effect
    // stay separate.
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

    // Goes through a box on several pages. Content that hangs over from one page is not below the
    // background on the next one.
    private void VisitParts(List<PaintLayer> parts)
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
            VisitDecoration(part.Box, part.Offset);
            Restore();
        }

        VisitChildren(children, true);
        foreach (var phase in Enum.GetValues<PaintPhase>())
        {
            foreach (var part in parts)
            {
                BeginPart(part);
                VisitOwnContent(part.Box, part.Offset, phase);
                VisitContent(part.Box, part.Offset, phase);
                Restore();
            }
        }

        VisitChildren(children, false);
    }

    private void BeginPart(PaintLayer part)
    {
        Save();
        Clip(part.Clips);
        if (BoxClips.FindClip(part.Box, part.Offset) is { } clip)
        {
            Clip(clip);
        }
    }

    // The result is false if the layer does not belong to an element. The background of the page is
    // behind the root element, and colors in it mix with this background.
    private bool BeginEffects(PaintLayer layer)
    {
        var isPlainRoot = layer.Node is LayoutBox { IsDocumentElement: true } && !StackingRules.HasEffect(layer.Node);
        if (isPlainRoot || layer.Node.Source is not Element element)
        {
            return false;
        }

        ImmutableArray<BackgroundArea> areas;
        if (layer.LineParts is { } lineParts)
        {
            areas = [.. lineParts.Select(index => _inlineAreas.Find(layer.Box, layer.Offset, index))];
        }
        else if (layer.Kind is PaintLayerKind.EmptyElement)
        {
            areas = [new BackgroundArea(new PhysicalRect(layer.Offset, default), default, default)];
        }
        else
        {
            areas = [BackgroundArea.Create(layer.Box, new PhysicalRect(layer.Offset, layer.Box.Size))];
        }

        BeginEffects(layer, element, areas);
        return true;
    }

    // Goes through a box as if it were a stacking context, for example a floating box.
    private void VisitCompletely(BoxFragment box, PhysicalOffset offset)
    {
        VisitDecoration(box, offset);
        VisitAllPhases(box, offset);
    }

    private void VisitContent(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var clip = BoxClips.FindOverflowClip(box, offset);
        if (clip is not null)
        {
            Save();
            Clip(clip);
        }

        if (box.Scroll is not null)
        {
            AddScrollPosition(box);
        }

        var storesChildren = box.Children.Length >= StoredSiblingCount && CanStoreBoxes;
        foreach (var child in box.Children)
        {
            VisitChild(child.Fragment, offset + child.Offset, phase, storesChildren);
        }

        if (box.Formula is not { ReplacesText: true })
        {
            VisitItems(box, offset, default, 0, box.Lines.Length, phase);
        }

        // As in Chrome, a hidden table hides the borders of all its cells, even if one of the cells
        // is visible.
        if (phase is PaintPhase.BlockBackgrounds && box.Style.Text.Visibility is CssValueKeyword.Visible)
        {
            VisitSharedBorders(box, offset);
        }

        if (clip is not null)
        {
            Restore();
        }
    }

    private void VisitChild(BoxFragment box, PhysicalOffset offset, PaintPhase phase, bool isStored)
    {
        if (box.IsHidden || (!IsTextMask && StackingRules.IsLayer(box.Node)))
        {
            return;
        }

        if (box.Node.IsFloating)
        {
            if (phase is PaintPhase.Floats)
            {
                VisitCompletely(box, offset);
            }

            return;
        }

        if (StackingRules.IsAtomic(box))
        {
            if (phase is PaintPhase.Foreground)
            {
                VisitCompletely(box, offset);
            }

            return;
        }

        // The parts of a table depend on each other, so only the whole table is stored.
        isStored &= box.Node is LayoutBox { Kind: LayoutBoxKind.Block or LayoutBoxKind.Flex or LayoutBoxKind.Grid or LayoutBoxKind.Table };
        if (isStored && AddStoredBox(box, offset, phase))
        {
            return;
        }

        if (phase is PaintPhase.BlockBackgrounds)
        {
            VisitDecoration(box, offset);
        }

        VisitOwnContent(box, offset, phase);
        VisitContent(box, offset, phase);
        if (isStored)
        {
            StoreBox(box, offset, phase);
        }
    }

    // The image of the box, or the line around it
    private void VisitOwnContent(BoxFragment box, PhysicalOffset offset, PaintPhase phase)
    {
        if (IsTextMask)
        {
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        if (box.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            // Shapes in a hidden image can be visible.
            if (phase is PaintPhase.Foreground && box.Node.Source is SvgRootElement hiddenSvg)
            {
                VisitDrawing(hiddenSvg, box, rect);
            }

            return;
        }

        if (phase is PaintPhase.Foreground)
        {
            StartForeground(box, offset);
            if (box.Node.Source is SvgRootElement svg)
            {
                VisitDrawing(svg, box, rect);
            }
            else if (box.Node is LayoutReplaced replaced)
            {
                AddImage(replaced, box, rect);
            }
            else if (box.Formula is { } formula)
            {
                AddFormula(formula, box, offset);
            }
        }
        else if (phase is PaintPhase.Outlines)
        {
            if (OutlineCollector.IsVisible(box.Style))
            {
                AddOutline(box.Node, box.Style, OutlineCollector.Find(box, offset));
            }

            VisitAreaOutline(box, rect);
        }
    }

    // A part of an image map does not have a box of its own, so its image displays the focus.
    private void VisitAreaOutline(BoxFragment box, PhysicalRect rect)
    {
        if (box.Node.Source is not ImageElement image
            || Tree.Document is not { HasFocus: true, FocusTarget: AreaElement area }
            || ImageMaps.FindMap(image)?.Contains(area) is not true)
        {
            return;
        }

        var style = Tree.Engine.GetStyle(area).Style;
        if (style.Border.OutlineStyle is CssValueKeyword.Auto && ImageMaps.CreatePath(area, rect, box.Style.EffectiveZoom) is { } path)
        {
            Save();
            Clip(PaintRect.Snap(rect.Shrink(box.Borders + box.Padding)));
            AddAreaOutline(area, style, path);
            Restore();
        }
    }

    // An SVG image starts at a whole pixel of the screen.
    private void VisitDrawing(SvgRootElement element, BoxFragment box, PhysicalRect rect)
    {
        var padding = box.Borders + box.Padding;
        var content = PaintRect.Snap(rect.Shrink(padding));
        var clip = ClipMargin.EndsAtContent(box)
            ? BoxClips.FindContentClip(box.Style, rect, padding) ?? new BoxClip(new RoundedRect(content))
            : BoxClips.FindOverflowClip(box, rect.Offset);
        Save();
        if (clip is not null)
        {
            Clip(clip);
        }

        if (box.Node is LayoutBox { IsDocumentElement: true } && !rect.IsEmpty)
        {
            // The drawing in a file fills all pixels of its box, even if the size of the box is not
            // a whole number.
            var pixels = PaintRect.Snap(rect);
            var scale = pixels.Size / PaintRect.FromExactRect(rect).Size;
            if (scale != Vector2.One)
            {
                Transform(Matrix3x2.CreateScale(scale, pixels.TopLeft));
            }
        }

        AddDrawing(element, box, content.TopLeft);
        Restore();
    }

    // The shadows, the background and the border of a box
    private void VisitDecoration(BoxFragment box, PhysicalOffset offset)
    {
        if (IsTextMask)
        {
            return;
        }

        switch (box.Node)
        {
            case LayoutTable:
                VisitTable(box, offset);
                return;
            case LayoutTableSection:
            case LayoutTableRow:
                if (box.Style.Text.Visibility is CssValueKeyword.Visible)
                {
                    AddTablePart(box, offset);
                }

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
            VisitVisibleDecoration(box, offset);
        }

        if (box.Gaps is { } gaps && gaps.CellCount <= MaximumRuledCellCount)
        {
            VisitGapRules(box, gaps, offset);
        }

        if (!ScrollbarRules.AreOnTop(box))
        {
            AddScrollbars(box, offset);
        }
    }

    // The table and the backgrounds of its columns, but not its captions
    private void VisitTable(BoxFragment table, PhysicalOffset offset)
    {
        if (table.Table is not { } parts)
        {
            return;
        }

        if (table.Style.Text.Visibility is CssValueKeyword.Visible)
        {
            var rect = table.Style.Direction.ToPhysical(parts.GridRect, table.Size).Move(offset);
            AddBox(new BoxDecoration(table, offset, BackgroundArea.Create(table, rect), true, parts.SharedBorders is null));
        }

        foreach (var column in parts.ColumnBoxes)
        {
            if (BackgroundImages.HasBackground(column.Column.Style))
            {
                AddColumnBackground(table, offset, column);
            }
        }
    }

    private void VisitVisibleDecoration(BoxFragment box, PhysicalOffset offset)
    {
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

        var hasBackground = box.Node.Source is null || box.Node.Source != PageBackground || box.Node.PseudoElement is not null;
        var rect = new PhysicalRect(offset, box.Size);
        var borderGap = default(PhysicalRect);
        if (box.Node is LayoutFieldset)
        {
            var border = FieldsetBorder.Create(box, offset);
            rect = border.Rect;
            borderGap = border.Gap;
        }

        var decoration = new BoxDecoration(box, offset, BackgroundArea.Create(box, rect), hasBackground, hasBorder, sharedBorders, borderGap);
        if (TableBackgrounds.FindClip(box, rect) is { } clip)
        {
            Save();
            Clip(clip);
            AddBox(decoration);
            Restore();
        }
        else
        {
            AddBox(decoration);
        }
    }

    // The lines between the columns and rows of a grid, of a flexbox, or of an element with
    // "column-count" or "column-width"
    private void VisitGapRules(BoxFragment box, GapGeometry gaps, PhysicalOffset offset)
    {
        // The rules of a box that can scroll belong to its content.
        var clip = box.Node is LayoutBox { IsScrollContainer: true }
            ? BoxClips.FindOverflowClip(box, offset)
            : null;
        if (clip is not null)
        {
            Save();
            Clip(clip);
        }

        var origin = offset - (box.Scroll?.Position ?? default);
        var hasColumnsOnTop = box.Style.Column.RuleOverlap is CssValueKeyword.ColumnOverRow;
        var lowerAxis = hasColumnsOnTop
            ? GridAxis.Rows
            : GridAxis.Columns;
        VisitRules(lowerAxis);
        VisitRules(lowerAxis.Opposite);
        if (clip is not null)
        {
            Restore();
        }

        void VisitRules(GridAxis axis)
        {
            foreach (var rule in GapRuleFinder.Find(box, gaps, axis))
            {
                AddRule(box.Node, new PlacedRule(PaintRect.Snap(rule.Rect.Move(origin)), rule.Side, rule.LineStyle, rule.Color));
            }
        }
    }
}
