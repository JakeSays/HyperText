using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Dom.Geometry;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// Creates the nodes for the visible elements of an image.
internal sealed class SvgTreeBuilder
{
    private const string Language = "en";
    private const float FullPercentage = 100;

    private readonly SvgScene _scene;

    // The elements around the current one, including those that display copies
    private readonly List<SvgElement> _path;

    // Whether the current elements are a copy for "use". They inherit their style from another place then.
    private bool _isCopy;

    // The path is only necessary for the elements of another file. It contains those around the copy.
    public SvgTreeBuilder(SvgScene scene, List<SvgElement>? path = null)
    {
        _scene = scene;
        _path = path ?? [];
    }

    // Adds nodes for everything in the element of the container.
    public void AddChildren(SvgContainer container)
    {
        AddChildren(container.Element, container, container.Style);
    }

    // Adds nodes for the element itself and everything in it.
    public void AddElement(SvgElement element, SvgContainer container)
    {
        AddChild(element, container, container.Style);
    }

    // The area of an "svg" or "symbol" element in the coordinates of its parent. The size of a copy can come from "use".
    public static PaintRect FindArea(
        SvgScene scene,
        SvgElement element,
        ComputedStyle style,
        Vector2 viewport,
        string? widthText = null,
        string? heightText = null)
    {
        var reader = new SvgLengthReader(scene.Styles, element, style, viewport);
        return PaintRect.FromSize(
            reader.Read("x", SvgAxis.Horizontal),
            reader.Read("y", SvgAxis.Vertical),
            float.Max(0, reader.ReadText(widthText ?? reader.FindText("width"), SvgAxis.Horizontal, FullPercentage)),
            float.Max(0, reader.ReadText(heightText ?? reader.FindText("height"), SvgAxis.Vertical, FullPercentage)));
    }

    // The style is that of the element, which is not the one of the container for "display: contents".
    private void AddChildren(SvgElement element, SvgContainer container, ComputedStyle style)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _path.Add(element);
        foreach (var child in element.ComposedChildren)
        {
            if (child is not SvgElement svgChild || !IsSupported(svgChild))
            {
                continue;
            }

            AddChild(svgChild, container, style);
            if (element is SvgSwitchElement)
            {
                // Only the first possible element is visible.
                break;
            }
        }

        _path.RemoveAt(_path.Count - 1);
    }

    private void AddChild(SvgElement element, SvgContainer container, ComputedStyle parentStyle)
    {
        var style = FindStyle(element, parentStyle);
        var display = style.Box.Display;
        if (display.IsNone || _scene.Budget.NodeCount <= 0)
        {
            return;
        }

        _scene.Budget.NodeCount--;
        switch (element)
        {
            case SvgUseElement use:
                AddCopy(use, container, style);
                break;
            case SvgRootElement or SvgGroupElement when display.IsContents:
                AddChildren(element, container, style);
                break;
            case SvgRootElement:
                AddImage(element, container, style, null, null);
                break;
            case SvgAnchorElement when _path.Exists(static ancestor => ancestor is SvgAnchorElement):
                // A link cannot contain another one.
                break;
            case SvgGroupElement:
            case SvgAnchorElement:
            case SvgSwitchElement:
                var group = new SvgContainer(element, style, container.ContentViewport, container);
                container.Children.Add(group);
                AddChildren(element, group, style);
                break;
            case SvgTextElement:
                var text = new SvgText(_scene, element, style, container.ContentViewport, container, _isCopy);
                container.Children.Add(text);
                AddTextContent(text.Root, style);
                break;
            case SvgImageElement image:
                container.Children.Add(new SvgImage(image, style, container.ContentViewport, container, _scene.References.FindImage(image, _isCopy)));
                break;
            case SvgForeignObjectElement foreignObject:
                AddForeignObject(foreignObject, container, style);
                break;
            default:
                if (SvgShapeFactory.Create(element, style, container.ContentViewport, container, _scene.Styles) is { } shape)
                {
                    container.Children.Add(shape);
                }

                break;
        }
    }

    // A copy inherits its style from the place where "use" is.
    private ComputedStyle FindStyle(SvgElement element, ComputedStyle parentStyle)
    {
        return _isCopy
            ? _scene.Styles.GetCopyStyle(element, parentStyle)
            : _scene.Styles.GetStyle(element).Style;
    }

    // The boxes in the element can contain further images.
    private void AddForeignObject(SvgForeignObjectElement element, SvgContainer container, ComputedStyle style)
    {
        var reader = new SvgLengthReader(_scene.Styles, element, style, container.ContentViewport);
        var origin = reader.Resolve(style.Geometry.X, style.Geometry.Y);
        var size = Vector2.Max(reader.Resolve(style.Box.Width, style.Box.Height), Vector2.Zero);
        var zoom = style.EffectiveZoom;
        var boxSize = new PhysicalSize(LayoutUnit.FromPixels(size.X * zoom), LayoutUnit.FromPixels(size.Y * zoom));
        var originalContainer = _isCopy
            ? null
            : container;
        if (_scene.LayoutForeignObject(element, boxSize, originalContainer) is { } box)
        {
            var area = PaintRect.FromSize(origin.X, origin.Y, size.X, size.Y);
            container.Children.Add(new SvgForeignObject(element, style, container.ContentViewport, container, area, box));
        }
    }

    private void AddTextContent(SvgTextSpan span, ComputedStyle style)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        _path.Add(span.Element);
        foreach (var child in span.Element.ComposedChildren)
        {
            if (child is Dom.Text { Data: not "" } text)
            {
                span.Content.Add(text);
                continue;
            }

            if (child is not SvgElement element || !IsTextPart(element, span) || !IsSupported(element) || _scene.Budget.NodeCount <= 0)
            {
                continue;
            }

            var childStyle = FindStyle(element, style);
            if (childStyle.Box.Display.IsNone)
            {
                continue;
            }

            _scene.Budget.NodeCount--;
            var childSpan = new SvgTextSpan(_scene, span.Text, element, childStyle, span);
            span.Content.Add(childSpan);
            AddTextContent(childSpan, childStyle);
        }

        _path.RemoveAt(_path.Count - 1);
    }

    // Whether the element can be a part of a text. The text can only follow a path as a whole or in a link.
    private static bool IsTextPart(SvgElement element, SvgTextSpan span)
    {
        var hasPlace = element is SvgTextSpanElement or SvgAnchorElement
            || (element is SvgTextPathElement && span.Element is SvgTextElement or SvgAnchorElement);
        return hasPlace && AllowsPart(span, element);
    }

    // Neither a link nor a path can be directly inside of another one. The place of a link decides what else it can contain.
    private static bool AllowsPart(SvgTextSpan span, SvgElement element)
    {
        return span.Element switch
        {
            SvgAnchorElement => element is not SvgAnchorElement && (span.ParentSpan is not { } parent || AllowsPart(parent, element)),
            SvgTextPathElement or SvgTextSpanElement => element is not SvgTextPathElement,
            _ => true,
        };
    }

    // An element with coordinates of its own
    private void AddImage(SvgElement element, SvgContainer container, ComputedStyle style, string? widthText, string? heightText)
    {
        var area = FindArea(_scene, element, style, container.ContentViewport, widthText, heightText);
        var viewBox = FindViewBox(element);
        if (SvgViewBoxes.IsEmpty(viewBox))
        {
            return;
        }

        var aspectRatio = element switch
        {
            SvgRootElement svg => svg.AspectRatio,
            SvgSymbolElement symbol => symbol.AspectRatio,
            _ => default,
        };
        var image = new SvgContainer(
            element,
            style,
            container.ContentViewport,
            container,
            area,
            SvgViewBoxes.FindTransform(viewBox, aspectRatio, area.Size),
            SvgScene.FindContentViewport(viewBox, area.Size));
        container.Children.Add(image);
        AddChildren(element, image, style);
    }

    private static DomRectangle? FindViewBox(SvgElement element)
    {
        return element switch
        {
            SvgRootElement svg => svg.ViewBox,
            SvgSymbolElement symbol => symbol.ViewBox,
            _ => null,
        };
    }

    private void AddCopy(SvgUseElement use, SvgContainer container, ComputedStyle style)
    {
        var target = container;
        if (!style.Box.Display.IsContents)
        {
            var reader = new SvgLengthReader(_scene.Styles, use, style, container.ContentViewport);
            var offset = reader.Resolve(style.Geometry.X, style.Geometry.Y);
            target = new SvgContainer(use, style, container.ContentViewport, container, offset);
            container.Children.Add(target);
        }

        if (_scene.References.FindOriginal(use, _isCopy) is not { Element: var original, Scene: var originalScene }
            || !IsCopyable(original)
            || !IsSupported(original))
        {
            return;
        }

        // An element cannot contain itself.
        var id = original.Id;
        if (original == use || _path.Exists(ancestor => ancestor == original || (ancestor.Document == original.Document && ancestor.Id == id)))
        {
            return;
        }

        // The styles of another file apply to its elements.
        var builder = originalScene == _scene
            ? this
            : new SvgTreeBuilder(originalScene, _path);
        builder.AddOriginal(use, original, target, style);
    }

    // The style is that of the element "use".
    private void AddOriginal(SvgUseElement use, SvgElement original, SvgContainer container, ComputedStyle style)
    {
        var wasCopy = _isCopy;
        _isCopy = true;
        _path.Add(use);
        if (original is SvgRootElement or SvgSymbolElement)
        {
            var originalStyle = _scene.Styles.GetCopyStyle(original, style);
            if (!originalStyle.Box.Display.IsNone)
            {
                AddImage(original, container, originalStyle, FindText(use, "width"), FindText(use, "height"));
            }
        }
        else
        {
            AddChild(original, container, style);
        }

        _path.RemoveAt(_path.Count - 1);
        _isCopy = wasCopy;
    }

    private static string? FindText(SvgElement element, string attribute)
    {
        return element.GetAttributeWithNamespace(null, attribute);
    }

    // Other elements make only sense once, for example a gradient.
    private static bool IsCopyable(SvgElement element)
    {
        return element.Name.LocalName is
            "a" or
            "circle" or
            "ellipse" or
            "g" or
            "image" or
            "line" or
            "path" or
            "polygon" or
            "polyline" or
            "rect" or
            "svg" or
            "switch" or
            "symbol" or
            "text" or
            "textPath" or
            "tspan" or
            "use";
    }

    // Whether the element does not require something else, such as another language of the user.
    private bool IsSupported(SvgElement element)
    {
        if (_isCopy && !IsCopyable(element))
        {
            return false;
        }

        if (element is not SvgGraphicsElement graphics)
        {
            return true;
        }

        if (FindText(element, "systemLanguage") is not null
            && !Array.Exists([.. graphics.SystemLanguages], static language => language.StartsWith(Language, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return FindText(element, "requiredExtensions") is null
            || (!graphics.RequiredExtensions.IsEmpty
                && Array.TrueForAll([.. graphics.RequiredExtensions], static address => address is NamespaceAddresses.Html or NamespaceAddresses.MathMl));
    }
}
