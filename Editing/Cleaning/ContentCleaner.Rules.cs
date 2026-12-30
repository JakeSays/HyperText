using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Editing.Cleaning;

// What the copy contains, and the parts that need another element than the original
internal sealed partial class ContentCleaner
{
    // Elements that run scripts, contain other pages, or only describe the document.
    public static bool IsRemoved(Element element)
    {
        const string Script = "script";
        const string Style = "style";
        return element.Tag is HtmlTag.Base
                or HtmlTag.Embed
                or HtmlTag.Frame
                or HtmlTag.Frameset
                or HtmlTag.Iframe
                or HtmlTag.Link
                or HtmlTag.Meta
                or HtmlTag.Script
                or HtmlTag.Style
                or HtmlTag.Template
                or HtmlTag.Title
            || element is SvgElement { Name.LocalName: Script or Style }
            || element is SvgAnimationElement;
    }

    // Whether the element is visible or not as a whole, together with its content.
    private static bool IsWhole(Element element)
    {
        return element is SvgRootElement or InputElement or SelectElement or TextAreaElement or MediaElement or CanvasElement;
    }

    private bool IsVisible(Text text)
    {
        // Spaces do not tell anything, and removing them could move the visible content.
        return string.IsNullOrWhiteSpace(text.Data) || (_text.FindBox(text) is { } box && _visibleNodes.Contains(box));
    }

    private bool IsOnPage(Element element, ComputedStyle style)
    {
        if (_text.FindBox(element) is { } box)
        {
            return !IsWhole(element) || _visibleNodes.Contains(box);
        }

        // These elements never have a box, and belong to the element around them.
        if (element.Tag is HtmlTag.Area or HtmlTag.Param or HtmlTag.Rp or HtmlTag.Source or HtmlTag.Track)
        {
            return true;
        }

        return !style.Box.Display.IsNone && !IsWhole(element) && element is not ImageElement;
    }

    // The elements "html" and "body" become normal blocks. Their size relates to the window, so it does not matter for the copy.
    private Element CopyRoot(Element element)
    {
        var copy = _document.CreateElement(HtmlTag.Div);
        foreach (var attribute in (HtmlAttribute[])[HtmlAttribute.Dir, HtmlAttribute.Lang])
        {
            if (element.GetAttribute(attribute) is { Length: > 0 } value)
            {
                copy.SetAttribute(attribute, value);
            }
        }

        var declarations = _inliner.FindDeclarations(element, true);
        declarations.RemoveAll(IsUselessOnRoot);
        SetStyle(copy, declarations);
        return copy;
    }

    private static bool IsUselessOnRoot(CssDeclaration declaration)
    {
        const double FullPercentage = 100;
        switch (declaration.Property)
        {
            // The attribute "lang" already defines the language.
            case CssPropertyId.WebkitLocale:
            case CssPropertyId.ColorScheme:
            case CssPropertyId.Height:
            case CssPropertyId.MaxHeight:
            case CssPropertyId.MinHeight:
            case CssPropertyId.OverflowX:
            case CssPropertyId.OverflowY:
                return true;
            case CssPropertyId.MarginBottom:
            case CssPropertyId.MarginLeft:
            case CssPropertyId.MarginRight:
            case CssPropertyId.MarginTop:
            case CssPropertyId.PaddingBottom:
            case CssPropertyId.PaddingLeft:
            case CssPropertyId.PaddingRight:
            case CssPropertyId.PaddingTop:
                return declaration.Value is CssNumericValue { Number: 0 };
            case CssPropertyId.MinWidth:
            case CssPropertyId.Width:
                return declaration.Value is CssNumericValue { IsPercentage: true, Number: FullPercentage } or CssKeywordValue { Keyword: CssValueKeyword.Auto };
            default:
                return false;
        }
    }

    // The copy of an image always has the picture that the user sees, even if the original offers several ones.
    private void CopyImage(Element image, ComputedStyle style, ContainerNode target)
    {
        var isVisible = _text.FindBox(image) is not { } box || _visibleNodes.Contains(box);
        if (!isVisible || IsTracker(style))
        {
            // Some messages use hidden images to keep other content apart.
            if (style.Box.Position is not (CssValueKeyword.Absolute or CssValueKeyword.Fixed))
            {
                target.AppendChild(CreateSpacer(image, style, _inliner));
            }

            return;
        }

        _hasAbsoluteBoxes |= style.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;
        _hasFloatingBoxes |= style.Box.Float is not CssValueKeyword.None;
        var copy = image is ImageElement
            ? CreateCopy(image, image.Name)
            : EmbeddedPicture.CreateImage(image, _isDraft);
        CopyStyle(image, style, copy);
        if (_imageSources.FindSource(image) is { } source && AttributeCleaner.CompleteAddress(_document, source.Address) is { } address)
        {
            copy.SetAttribute(HtmlAttribute.Src, address);
            if (source.Density != 1 && !address.Contains(' '))
            {
                // The picture has more pixels than its place, and only this attribute can tell that.
                var sourceSet = string.Create(CultureInfo.InvariantCulture, $"{address} {source.Density}x");
                copy.SetAttribute(HtmlAttribute.Srcset, sourceSet);
            }
        }

        target.AppendChild(copy);
    }

    // Whether an image is too small to show anything. Such images tell the sender who reads a message.
    public static bool IsTracker(ComputedStyle style)
    {
        return IsTiny(style.Box.Width) && IsTiny(style.Box.Height);

        bool IsTiny(StyleLength length)
        {
            return length.Kind is StyleLengthKind.Pixels && length.Number <= style.EffectiveZoom;
        }
    }

    // An empty element with the size of a removed image, so that everything else stays in its place
    public static Element CreateSpacer(Element image, ComputedStyle style, StyleInliner inliner)
    {
        var spacer = image.Document.CreateElement(HtmlTag.Span);
        var declarations = inliner.FindDeclarations(image, true);
        declarations.RemoveAll(static item => item.Property is CssPropertyId.BackgroundImage or CssPropertyId.AspectRatio);
        if (style.Box.Display.IsInline)
        {
            declarations.RemoveAll(static item => item.Property is CssPropertyId.Display);
            declarations.Add(new CssDeclaration(CssPropertyId.Display, CssKeywordValue.Create(CssValueKeyword.InlineBlock), false));
        }

        SetStyle(spacer, declarations);
        return spacer;
    }

    // One empty element for each line of a removed text. The text can be a part of the line only, so the element is as high as the line,
    // but does not move the rest of it.
    private void AddSpacers(List<Vector2> sizes, ContainerNode target)
    {
        foreach (var size in sizes)
        {
            var spacer = _document.CreateElement(HtmlTag.Span);
            var style = string.Create(
                CultureInfo.InvariantCulture,
                $"display: inline-block; vertical-align: top; width: {size.X:0.##}px; height: {size.Y:0.##}px");
            spacer.SetAttribute(HtmlAttribute.Style, style);
            target.AppendChild(spacer);
        }
    }

    // Whether the message itself defines the part. The copy has all others anyway.
    private bool HasOwnPart(Element element, CssPseudoElement part)
    {
        return _generatedContents.Find(element, part) is not null
            && _styles.FindDeclarations(element, part).Exists(static item => !item.IsImplicit);
    }

    // The content of "::before" or "::after" as an element, or null. Such content cannot be directly in a table.
    private Element? CreatePart(Element element, CssPseudoElement part)
    {
        if (IsWhole(element)
            || element.Tag is HtmlTag.Table or HtmlTag.Thead or HtmlTag.Tbody or HtmlTag.Tfoot or HtmlTag.Tr or HtmlTag.Colgroup
            || !HasOwnPart(element, part)
            || _styles.GetStyle(element).FindPseudoElement(part) is not { } style)
        {
            return null;
        }

        _hasAbsoluteBoxes |= style.Box.Position is CssValueKeyword.Absolute or CssValueKeyword.Fixed;
        _hasFloatingBoxes |= style.Box.Float is not CssValueKeyword.None;
        var result = _document.CreateElement(HtmlTag.Span);
        var declarations = _inliner.FindDeclarations(element, part);
        declarations.RemoveAll(static item => item.Property is CssPropertyId.Content);
        SetStyle(result, declarations);
        var addresses = new Queue<string>();
        CollectAddresses(style.Rare.Content, addresses);
        foreach (var node in _generatedContents.Find(element, part)!)
        {
            var isVisible = _visibleNodes.Contains(node);
            if (node is LayoutText text)
            {
                if (isVisible || string.IsNullOrWhiteSpace(text.Text))
                {
                    result.AppendChild(_document.CreateText(text.Text));
                }
            }
            else if (addresses.TryDequeue(out var address) && isVisible)
            {
                var image = _document.CreateElement(HtmlTag.Img);
                image.SetAttribute(HtmlAttribute.Src, address);
                result.AppendChild(image);
            }
        }

        return result;
    }

    // The images in the property "content", in their order
    private static void CollectAddresses(CssValue content, Queue<string> addresses)
    {
        switch (content)
        {
            case CssUrlValue url:
                addresses.Enqueue(url.Address);
                break;
            case CssListValue { Separator: CssListSeparator.Slash } alternatives:
                // The rest is a description of the images.
                CollectAddresses(alternatives.Values[0], addresses);
                break;
            case CssListValue list:
                foreach (var item in list.Values)
                {
                    CollectAddresses(item, addresses);
                }

                break;
            default:
                break;
        }
    }
}
