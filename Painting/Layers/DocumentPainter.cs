// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Colors;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Effects;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Forms;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Outlines;
using Std.Html.Painting.Pages;
using Std.Html.Painting.Svg;
using Std.Html.Painting.Text;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Layers;

// Creates the display list of a page. The order of drawing is that of the standard "CSS 2", appendix E.
internal sealed class DocumentPainter
{
    private readonly DisplayListBuilder _list;
    private readonly LayoutTree _tree;
    private readonly SkiaFontProvider _fonts;
    private readonly BackgroundPainter _backgrounds;
    private readonly BoxPainter _boxes;
    private readonly TablePainter _tables;
    private readonly TextPainter _texts;
    private readonly SvgScene _scene;
    private readonly SvgPainter _shapes;

    // The elements that draw lines at the texts of the current line
    private Dictionary<TextDecoration, DecoratingBox> _decoratingBoxes = CreateDecoratingBoxes();

    // The element whose background fills the whole page
    private readonly Element? _pageBackground;

    // While the text of a box only serves as a mask, everything has this color.
    private PaintColor? _maskColor;

    private DocumentPainter(LayoutTree tree, SvgScene shapes, DisplayListBuilder list)
    {
        _tree = tree;
        _list = list;
        _fonts = shapes.Fonts;
        _backgrounds = new BackgroundPainter(_list, tree.Images, tree.WindowSize);
        _boxes = new BoxPainter(_list, _backgrounds);
        _tables = new TablePainter(_list, _boxes, _backgrounds);
        _texts = new TextPainter(_list, _fonts);
        _scene = shapes;
        _shapes = new SvgPainter(_list, shapes);
        _pageBackground = FindPageBackground(tree.Document);
    }

    // The fragment is the result of the layout for the whole page. The size is that of the visible page, which can be larger than
    // the window.
    public static DisplayList Paint(LayoutTree tree, BoxFragment page, SvgScene shapes, PhysicalSize pageSize)
    {
        var painter = new DocumentPainter(tree, shapes, new DisplayListBuilder(shapes.Limits));
        var pageRect = new PhysicalRect(default, pageSize);
        if (tree.ImageSize is null)
        {
            painter.DrawPaper(tree.Document, pageRect);
        }

        painter.DrawPageBackground(page, pageRect);
        painter.DrawLayer(new PaintLayer(page, default, null, null), true);
        return painter._list.Build();
    }

    // Draws the HTML inside of an SVG image. The caller takes care of the transformation and the effects of the element.
    public static void PaintForeignObject(DisplayListBuilder list, SvgScene shapes, SvgForeignObject element)
    {
        var painter = new DocumentPainter(shapes.Tree, shapes, list);
        list.Save();
        list.Transform(element.BoxTransform);
        painter.DrawBoxLayer(new PaintLayer(element.Box, element.Offset, null, null));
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

        return !BackgroundLayer.HasBackground(rootStyle.Style) && root is HtmlElement { Tag: HtmlTag.Html } && document.Body is { RenderingData: ElementStyle } body
            ? body
            : root;
    }

    // The color behind everything. A document with a dark design relies on a dark one.
    private void DrawPaper(Document document, PhysicalRect pageRect)
    {
        const uint White = 0xFFFFFFFF;
        const uint Dark = 0xFF121212;
        var isDark = document.DocumentElement?.RenderingData is ElementStyle { Style.IsDark: true };
        var color = CssColor.CreateFromBytes(isDark
            ? Dark
            : White);
        _list.Fill(PaintRect.Snap(pageRect), new SolidFill(PaintColor.Create(color)), default);
    }

    private void DrawPageBackground(BoxFragment page, PhysicalRect pageRect)
    {
        if (_pageBackground?.RenderingData is not ElementStyle { Style: var style } || page.Children.IsEmpty)
        {
            return;
        }

        // The images relate to the root element, even if the background is that of the body.
        var root = page.Children[0];
        var rootRect = new PhysicalRect(root.Offset, root.Fragment.Size);
        var area = new BackgroundArea(pageRect, rootRect, default, default, BoxSides.All, false);
        _backgrounds.Draw(style, page.Style, area);
    }

    // Draws a box together with everything that belongs to it, on top of what is there already.
    private void DrawLayer(PaintLayer layer, bool isPage = false)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var isStackingContext = isPage || layer.IsStackingContext;
        _list.Save();
        layer.Clips?.AddTo(_list);
        var effects = isStackingContext
            ? BeginEffects(layer)
            : null;
        if (layer.ItemIndex is null && !isPage && BoxClips.FindClip(layer.Box, layer.Offset) is { } clip)
        {
            _list.Clip(clip);
        }

        var children = isStackingContext
            ? LayerCollector.Collect(layer)
            : [];

        if (layer.ItemIndex is { } itemIndex)
        {
            DrawChildren(children, true);
            FindDecoratingBoxes(layer.Box, itemIndex);
            foreach (var phase in Enum.GetValues<PaintPhase>())
            {
                DrawInlineBox(layer.Box, layer.Offset, itemIndex, phase);
            }
        }
        else
        {
            if (!isPage)
            {
                DrawDecoration(layer.Box, layer.Offset);
            }

            DrawChildren(children, true);
            DrawAllPhases(layer.Box, layer.Offset);
        }

        DrawChildren(children, false);
        if (effects is not null)
        {
            _shapes.Effects.End(effects);
        }

        _list.Restore();
    }

    // Draws a box with all layers in it, but without its own effects.
    private void DrawBoxLayer(PaintLayer layer)
    {
        var children = LayerCollector.Collect(layer);
        DrawDecoration(layer.Box, layer.Offset);
        DrawChildren(children, true);
        DrawAllPhases(layer.Box, layer.Offset);
        DrawChildren(children, false);
    }

    private void DrawChildren(List<PaintLayer> children, bool isBelow)
    {
        foreach (var child in children)
        {
            if (child.Index < 0 == isBelow)
            {
                DrawLayer(child);
            }
        }
    }

    // The result is null for the page itself, which is not an element.
    private EffectScope? BeginEffects(PaintLayer layer)
    {
        if (layer.Node.Source is not Element element)
        {
            return null;
        }

        var style = layer.Node.Style;
        var box = layer.Box;
        var rect = new PhysicalRect(layer.Offset, box.Size);
        if (layer.ItemIndex is { } index)
        {
            var item = box.Lines[index];
            box = item.Box!;
            rect = item.Rect.Move(layer.Offset);
        }
        else if (layer.Node is LayoutBox && StackingRules.HasTransform(style))
        {
            _list.Transform(TransformFactory.Create(style, rect));
        }

        var wholeBox = layer.ItemIndex is null
            ? box
            : null;
        return _shapes.Effects.Begin(new BoxEffectTarget(element, style, rect, box.Borders, box.Padding, wholeBox));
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

        DrawItems(box, offset, default, 0, box.Lines.Length, phase);
        if (phase is PaintPhase.BlockBackgrounds)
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
        if (_maskColor is null && StackingRules.IsLayer(box.Node))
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
        if (_maskColor is not null || box.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        if (phase is PaintPhase.Foreground && box.Node.Source is SvgRootElement svg)
        {
            DrawShapes(svg, box, rect);
        }
        else if (phase is PaintPhase.Foreground && box.Node is LayoutReplaced replaced)
        {
            ImagePainter.Draw(_list, replaced, box, rect);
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
        var style = box.Style;
        _list.Save();
        if (style.Box.OverflowX is not CssValueKeyword.Visible || style.Box.OverflowY is not CssValueKeyword.Visible)
        {
            if (BorderShapes.HasRadius(style))
            {
                var widths = new EdgeWidths(
                    padding.Top.ToNearestInteger(),
                    padding.Right.ToNearestInteger(),
                    padding.Bottom.ToNearestInteger(),
                    padding.Left.ToNearestInteger());
                _list.Clip(BorderShapes.GetExpandedBorder(style, rect, widths * -1, BoxSides.All));
            }
            else
            {
                _list.Clip(content);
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

        if (ResizerPainter.IsNecessary(box))
        {
            var rect = PaintRect.Snap(new PhysicalRect(offset, box.Size));
            ResizerPainter.Draw(_list, box, rect, box.Node.Tree.ScreenScale);
        }
    }

    private void DrawVisibleDecoration(BoxFragment box, PhysicalOffset offset)
    {
        var style = box.Style;
        var hasBorder = true;
        if (box.Node is LayoutTableCell cell)
        {
            var table = FindTable(cell);
            var hasSharedBorders = table is { HasCollapsedBorders: true };
            if (!hasSharedBorders && style.List.EmptyCells is CssValueKeyword.Hide && !box.HasContent)
            {
                return;
            }

            hasBorder = !hasSharedBorders;
        }

        var hasBackground = box.Node.Source is null || box.Node.Source != _pageBackground || box.Node.PseudoElement is not null;
        var area = new BackgroundArea(new PhysicalRect(offset, box.Size), box.Borders, box.Padding);
        if (style.Rare.ControlAppearance is not ControlAppearance.None)
        {
            _boxes.DrawControl(box, area);
            return;
        }

        if (box.Node is LayoutFieldset)
        {
            var border = FieldsetBorder.Create(box, offset);
            var borderArea = new BackgroundArea(border.Rect, box.Borders, box.Padding);
            _boxes.Draw(style, borderArea, hasBackground, hasBorder, () => DrawTextMask(box, offset), null, border.Gap);
            return;
        }

        _boxes.Draw(style, area, hasBackground, hasBorder, () => DrawTextMask(box, offset));
    }

    private static LayoutTable? FindTable(LayoutNode node)
    {
        var parent = node.Parent;
        while (parent is not null and not LayoutTable)
        {
            parent = parent.Parent;
        }

        return parent as LayoutTable;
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
                    DrawItems(block, offset, item.Rect.Offset, i + 1, i + 1 + item.DescendantCount, phase);
                    break;
                case LineItemKind.Text:
                case LineItemKind.GeneratedText:
                    if (phase is PaintPhase.Foreground)
                    {
                        DrawText(item, offset, parentOffset);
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
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }

            i += item.DescendantCount + 1;
        }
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
            AddDecoratingBoxes(item.Style, item.Rect.Offset + new PhysicalOffset(box.Borders.Left + box.Padding.Left, box.Borders.Top + box.Padding.Top));
            DrawInlineDecoration(block, offset, index);
        }
        else if (phase is PaintPhase.Outlines && _maskColor is null && OutlinePainter.IsVisible(item.Style) && OutlineCollector.IsFirstPart(block, index))
        {
            OutlinePainter.Draw(_list, item.Style, OutlineCollector.FindInLines(block, offset, item.Node));
        }

        DrawItems(block, offset, item.Rect.Offset, index + 1, index + 1 + item.DescendantCount, phase);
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

        var sides = BoxSides.All;
        if (!box.HasLeftEdge)
        {
            sides &= style.Direction.IsHorizontal
                ? ~BoxSides.Left
                : ~BoxSides.Top;
        }

        if (!box.HasRightEdge)
        {
            sides &= style.Direction.IsHorizontal
                ? ~BoxSides.Right
                : ~BoxSides.Bottom;
        }

        var rect = item.Rect.Move(offset);
        var positioningRect = sides is BoxSides.All
            ? rect
            : FindStrip(block, index, rect);
        var area = new BackgroundArea(rect, positioningRect, box.Borders, box.Padding, sides, sides is BoxSides.All);
        _boxes.Draw(style, area, true, true, () => DrawInlineMask(block, offset, index));
    }

    private void DrawInlineMask(BoxFragment block, PhysicalOffset offset, int index)
    {
        var previousColor = _maskColor;
        _maskColor = PaintColor.Black;
        var item = block.Lines[index];
        DrawItems(block, offset, item.Rect.Offset, index + 1, index + 1 + item.DescendantCount, PaintPhase.Foreground);
        _maskColor = previousColor;
    }

    // The background of an element in several lines is a single strip, as if there was only one long line. Each part shows the
    // piece after that of the line before.
    private static PhysicalRect FindStrip(BoxFragment block, int index, PhysicalRect rect)
    {
        var before = LayoutUnit.Zero;
        var total = LayoutUnit.Zero;
        var isHorizontal = block.Style.Direction.IsHorizontal;
        for (var i = 0; i < block.Lines.Length; i++)
        {
            var item = block.Lines[i];
            if (item.Box is not { IsInlineBox: true } || item.Node != block.Lines[index].Node)
            {
                continue;
            }

            var length = isHorizontal
                ? item.Rect.Size.Width
                : item.Rect.Size.Height;
            before += i < index
                ? length
                : LayoutUnit.Zero;
            total += length;
        }

        var ownLength = isHorizontal
            ? rect.Size.Width
            : rect.Size.Height;
        var distance = block.Lines[index].Style.Direction.IsRightToLeft
            ? total - before - ownLength
            : before;
        return isHorizontal
            ? new PhysicalRect(new PhysicalOffset(rect.Left - distance, rect.Top), new PhysicalSize(total, rect.Size.Height))
            : new PhysicalRect(new PhysicalOffset(rect.Left, rect.Top - distance), new PhysicalSize(rect.Size.Width, total));
    }

    private void DrawText(LineItem item, PhysicalOffset offset, PhysicalOffset parentOffset)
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

        _texts.Draw(item, offset, parentOffset.Top, boxes, _maskColor);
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

    // Repeats what happens in a line before an inline element, because the element is drawn separately.
    private void FindDecoratingBoxes(BoxFragment block, int index)
    {
        var start = index;
        while (block.Lines[start].Kind is not LineItemKind.Line)
        {
            start--;
        }

        StartLine(block.Lines[start]);
        for (var i = start + 1; i < index; i++)
        {
            var item = block.Lines[i];
            if (item.Box is null or { IsInlineBox: true })
            {
                var padding = item.Box is { } box
                    ? new PhysicalOffset(box.Borders.Left + box.Padding.Left, box.Borders.Top + box.Padding.Top)
                    : default;
                AddDecoratingBoxes(item.Style, item.Rect.Offset + padding);
            }
        }
    }
}
