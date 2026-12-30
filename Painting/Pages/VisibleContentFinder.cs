using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Effects;
using HyperText.Painting.Geometry;
using HyperText.Painting.Layers;
using HyperText.Painting.Planes;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Pages;

// Finds the boxes and texts of a page that a person can see. Many messages contain more than that, for example a preview text that is
// transparent, cut off, or in the color of its background. In case of doubt, the content counts as visible.
internal sealed class VisibleContentFinder
{
    // In CSS pixels. A person cannot read smaller letters.
    private const float MinimumTextSize = 2;

    private const float MinimumOpacity = 0.05f;

    // From 0 to 1. A person cannot see a smaller difference between two colors.
    private const float MinimumContrast = 0.02f;

    private const float Infinity = 1e7f;

    // How many pixels of the screen a CSS pixel has
    private readonly float _scale;

    private readonly VisibleContent _content = new();
    private readonly Dictionary<LayoutNode, float> _opacities = [];

    // The areas of boxes that can be behind the text of other boxes
    private readonly List<Area> _movedBoxes = [];

    // The texts in the color of their background
    private readonly List<Area> _faintTexts = [];

    private VisibleContentFinder(float scale)
    {
        _scale = scale;
    }

    public static VisibleContent Find(RenderedPage page)
    {
        var finder = new VisibleContentFinder(page.Tree.PageScale);

        // The user cannot scroll to anything before the start of the page.
        finder.AddBox(page.Root, default, PlaneTransform.Container, new PaintRect(0, 0, Infinity, Infinity));
        finder.AddCoveredTexts();
        return finder._content;
    }

    // The clip is in the coordinates of the page, and the offset is in those of the plane.
    private void AddBox(BoxFragment box, PhysicalOffset offset, PlaneTransform outerPlane, PaintRect clip)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            AddAll(box.Node);
            return;
        }

        var rect = new PhysicalRect(offset, box.Size);
        var plane = outerPlane.Enter(box, offset);
        var matrix = plane.FlatMatrix;
        var isHidden = plane.IsHidden || plane.IsSingular;
        if (BoxClips.FindClip(box, offset) is { } ownClip)
        {
            clip = clip.Intersect(ownClip.Rect.Transform(matrix));
        }

        clip = LimitToClipPath(box, rect, matrix, clip);
        var area = PaintRect.FromExactRect(rect).Transform(matrix);
        if (IsMoved(box.Node))
        {
            _movedBoxes.Add(new Area(box.Node, area));
        }

        // The size of a missing image is not known.
        var isVisible = area.IsEmpty || area.Intersects(clip);
        if (isVisible && !isHidden && IsDrawn(box.Node))
        {
            _content.Nodes.Add(box.Node);
        }

        clip = LimitToOverflow(box, offset, matrix, clip);
        foreach (var child in box.Children)
        {
            AddBox(child.Fragment, offset + child.Offset, plane, clip);
        }

        var lineHeight = LayoutUnit.Zero;
        foreach (var item in box.Lines)
        {
            switch (item.Kind)
            {
                case LineItemKind.Line:
                    lineHeight = item.Rect.Size.Height;
                    break;
                case LineItemKind.Annotation:
                case LineItemKind.GeneratedText:
                    break;
                case LineItemKind.Text when !item.IsHidden && isHidden:
                    AddHiddenLine(item, lineHeight);
                    break;
                case LineItemKind.Text when !item.IsHidden:
                    AddText(item, lineHeight, offset, matrix, clip);
                    break;
                case LineItemKind.Text:
                    break;
                case LineItemKind.Box when item is { IsHidden: false, Box: { IsInlineBox: false } innerBox }:
                    AddBox(innerBox, offset + item.Rect.Offset, plane, clip);
                    break;
                case LineItemKind.Box:
                    break;
                default:
                    throw new InvalidOperationException($"The kind {item.Kind} is not defined.");
            }
        }
    }

    private void AddText(LineItem item, LayoutUnit lineHeight, PhysicalOffset offset, Matrix4x4 matrix, PaintRect clip)
    {
        var area = PaintRect.FromExactRect(item.Rect.Move(offset)).Transform(matrix);
        if (area.Width <= 0)
        {
            // Characters that lack a width can still change the letters beside them.
            if (IsDrawn(item.Node) && area.Height > 0 && clip.Contains(area.TopLeft))
            {
                _content.Nodes.Add(item.Node);
            }

            return;
        }

        var visibleArea = area.Intersect(clip);
        if (visibleArea.IsEmpty && IsInAbsoluteBox(item.Node))
        {
            // The box of such a text does not influence any other place.
            return;
        }

        var minimumSize = MinimumTextSize * _scale;
        var isTooSmall = visibleArea.Height < minimumSize || visibleArea.Width < float.Min(minimumSize, area.Width);
        if (isTooSmall || !IsDrawn(item.Node) || IsTransparent(item))
        {
            AddHiddenLine(item, lineHeight);
        }
        else if (HasColorOfBackground(item))
        {
            // The text can still be visible because of another box.
            AddHiddenLine(item, lineHeight);
            _faintTexts.Add(new Area(item.Node, visibleArea));
        }
        else
        {
            _content.Nodes.Add(item.Node);
        }
    }

    private void AddHiddenLine(LineItem item, LayoutUnit lineHeight)
    {
        if (!_content.HiddenLines.TryGetValue(item.Node, out var sizes))
        {
            sizes = [];
            _content.HiddenLines.Add(item.Node, sizes);
        }

        sizes.Add(new Vector2(item.Rect.Size.Width.ToSingle(), lineHeight.ToSingle()) / _scale);
    }

    // A text in the color of its background is visible if another box is between them.
    private void AddCoveredTexts()
    {
        foreach (var text in _faintTexts)
        {
            foreach (var box in _movedBoxes)
            {
                if (box.Rect.Intersects(text.Rect) && !IsAncestor(box.Node, text.Node))
                {
                    _content.Nodes.Add(text.Node);
                    break;
                }
            }
        }
    }

    // Everything in a tree that is too deep counts as visible.
    private void AddAll(LayoutNode root)
    {
        var nodes = new Stack<LayoutNode>();
        nodes.Push(root);
        while (nodes.TryPop(out var node))
        {
            _content.Nodes.Add(node);
            if (node is LayoutContainer container)
            {
                foreach (var child in container.Children)
                {
                    nodes.Push(child);
                }
            }
        }
    }

    private static PaintRect LimitToClipPath(BoxFragment box, PhysicalRect rect, Matrix4x4 matrix, PaintRect clip)
    {
        // A clip path in an SVG image is an element with any content, and nobody uses it to hide text.
        if (box.Node is not { Source: Element element, PseudoElement: null }
            || box.Style.Effect.ClipPath is CssUrlValue or CssKeywordValue { Keyword: CssValueKeyword.None or CssValueKeyword.Initial })
        {
            return clip;
        }

        var target = new BoxEffectTarget(element, box.Style, new BackgroundArea(rect, box.Borders, box.Padding), null);
        return EffectPainter.FindClipShape(target, box.Style.Effect.ClipPath) is { } path
            ? clip.Intersect(path.FindBounds().Transform(matrix))
            : clip;
    }

    // The user can scroll to the rest of a box with a scroll bar, unless the box does not have any size.
    private static PaintRect LimitToOverflow(BoxFragment box, PhysicalOffset offset, Matrix4x4 matrix, PaintRect clip)
    {
        if (BoxClips.FindOverflowClip(box, offset) is not { } shape)
        {
            return clip;
        }

        var rect = shape.Rect;
        if (rect is { Width: > 0, Height: > 0 })
        {
            var right = box.Style.Box.OverflowX is CssValueKeyword.Auto or CssValueKeyword.Scroll
                ? Infinity
                : rect.Right;
            var bottom = box.Style.Box.OverflowY is CssValueKeyword.Auto or CssValueKeyword.Scroll
                ? Infinity
                : rect.Bottom;
            rect = new PaintRect(rect.Left, rect.Top, right, bottom);
        }

        return clip.Intersect(rect.Transform(matrix));
    }

    // Whether a box can be at a place that belongs to others. This is the case for more boxes than necessary, but never for fewer.
    private static bool IsMoved(LayoutNode node)
    {
        var edges = node.Style.Edge;
        return node.IsFloatingOrAbsolute
            || StackingRules.IsLayer(node)
            || edges.MarginTop.Resolve(0) < 0
            || edges.MarginBottom.Resolve(0) < 0
            || edges.MarginLeft.Resolve(0) < 0
            || edges.MarginRight.Resolve(0) < 0;
    }

    private bool IsDrawn(LayoutNode node)
    {
        return node.IsVisible && FindOpacity(node) >= MinimumOpacity;
    }

    // The product of the opacities of a box and of all boxes around it. Anonymous boxes only copy inherited properties.
    private float FindOpacity(LayoutNode start)
    {
        var path = new Stack<LayoutNode>();
        var opacity = 1f;
        for (var node = start; node is not null; node = node.Parent)
        {
            if (_opacities.TryGetValue(node, out var knownOpacity))
            {
                opacity = knownOpacity;
                break;
            }

            path.Push(node);
        }

        while (path.TryPop(out var node))
        {
            // A text has the style of its element, which counts already.
            if (node is not LayoutText)
            {
                opacity *= node.Style.Effect.Opacity * FindFilterOpacity(node.Style.Effect.Filter);
            }

            _opacities[node] = opacity;
        }

        return opacity;
    }

    private static float FindFilterOpacity(CssValue filter)
    {
        const float FullPercentage = 100;
        switch (filter)
        {
            case CssListValue list:
                var opacity = 1f;
                foreach (var item in list.Values)
                {
                    opacity *= FindFilterOpacity(item);
                }

                return opacity;
            case CssFunctionValue { Name: CssValueKeyword.Opacity, Arguments: [CssNumericValue number] }:
                return number.IsPercentage
                    ? (float)number.Number / FullPercentage
                    : (float)number.Number;
            default:
                return 1;
        }
    }

    // Whether more than the letters shows the place of a text, for example the line below a link.
    private static bool HasOutline(ComputedStyle style)
    {
        return style.Text.TextShadow is not CssKeywordValue
            || style.Text.WebkitTextStrokeWidth > 0
            || style.Text.WebkitTextDecorationsInEffect is not StyleTextLines.None;
    }

    private static bool IsTransparent(LineItem item)
    {
        if (HasOutline(item.Style) || item.Style.Resolve(item.Style.Text.WebkitTextFillColor).Alpha >= MinimumOpacity)
        {
            return false;
        }

        for (var node = item.Node.Parent; node is not null; node = node.Parent)
        {
            if (IsLimitedToText(node.Style.Background.BackgroundClip))
            {
                return false;
            }
        }

        return true;
    }

    // Whether nothing separates a text from its background. The result is false if the background contains more than a single color.
    private static bool HasColorOfBackground(LineItem item)
    {
        const uint White = 0xFFFFFFFF;
        var color = item.Style.Resolve(item.Style.Text.WebkitTextFillColor);
        if (HasOutline(item.Style) || !color.IsOpaque)
        {
            return false;
        }

        for (var node = item.Node.Parent; node is not null; node = node.Parent)
        {
            var background = node.Style.Background;
            if (HasImage(background.BackgroundImage) || HasImage(node.Style.Border.BorderImageSource) || IsLimitedToText(background.BackgroundClip))
            {
                return false;
            }

            var backgroundColor = node.Style.Resolve(background.BackgroundColor);
            if (backgroundColor.Alpha > 0)
            {
                return backgroundColor.IsOpaque && AreSimilar(color, backgroundColor);
            }
        }

        // If all of them lack a background, the text is on the white window.
        return !item.Style.IsDark && AreSimilar(color, CssColor.CreateFromBytes(White));
    }

    private static bool HasImage(CssValue images)
    {
        return images is CssListValue list
            ? list.Values.Any(HasImage)
            : images is not CssKeywordValue;
    }

    // Such a background is only visible in the shape of the letters.
    private static bool IsLimitedToText(CssValue backgroundClip)
    {
        return backgroundClip switch
        {
            CssKeywordValue { Keyword: CssValueKeyword.Text } => true,
            CssListValue list => list.Values.Any(IsLimitedToText),
            _ => false,
        };
    }

    private static bool AreSimilar(CssColor first, CssColor second)
    {
        var difference = Vector3.Abs(first.ToSrgb() - second.ToSrgb());
        return float.Max(difference.X, float.Max(difference.Y, difference.Z)) < MinimumContrast;
    }

    private static bool IsInAbsoluteBox(LayoutNode start)
    {
        for (var node = start; node is not null; node = node.Parent)
        {
            if (node.IsAbsolute)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAncestor(LayoutNode ancestor, LayoutNode node)
    {
        var current = node;
        while (current is not null && current != ancestor)
        {
            current = current.Parent;
        }

        return current is not null;
    }

    private readonly struct Area
    {
        public LayoutNode Node { get; }

        public PaintRect Rect { get; }

        public Area(LayoutNode node, PaintRect rect)
        {
            Node = node;
            Rect = rect;
        }
    }
}
