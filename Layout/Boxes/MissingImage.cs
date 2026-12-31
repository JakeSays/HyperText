// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Forms;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// Creates the boxes for an image that the host does not deliver: an icon and the alternative text.
internal static class MissingImage
{
    private const float IconSize = 16;

    // The icon needs this many pixels together with the border and the padding of the frame.
    private const float SmallestFrameSize = 18;

    public static LayoutContainer Create(LayoutTree tree, Element image, ComputedStyle style, ReplacedContent? icon)
    {
        var width = style.Box.Width;
        var height = style.Box.Height;
        if (tree.IsQuirksMode)
        {
            // Old documents expect a square if they only define one of the sizes.
            if (height.IsAuto)
            {
                height = width;
            }
            else if (width.IsAuto)
            {
                width = height;
            }
        }

        var text = FindText(image, tree.Texts);
        var hasFrame = HasFrame(tree, image, style, width, height);
        var hostStyle = tree.Styles.CreateMissingImage(style, width, height, hasFrame);

        // As in Chrome, the text of a button can be a part of the line, while that of an image
        // always has a box of its own.
        LayoutContainer host = image is InputElement && hostStyle.Box.Display == StyleDisplay.Inline
            ? new LayoutInline(tree, image, hostStyle)
            : new LayoutBlock(tree, image, hostStyle);
        LayoutContainer container = hasFrame
            ? new LayoutBlock(tree, null, tree.Styles.CreateMissingImageFrame(host.Style, !IsSmall(width, height)))
            : new LayoutInline(tree, null, tree.Styles.CreateAnonymous(host.Style, StyleDisplay.Inline));
        container.Parent = host;
        var hasIcon = hasFrame
            ? !IsSmall(width, height)
            : !RepresentsNothing(image, text);
        if (hasIcon)
        {
            var iconStyle = tree.Styles.CreateMissingImageIcon(container.Style, IconSize);
            container.Add(new LayoutReplaced(tree, null, iconStyle, icon ?? ReplacedContent.Missing));
        }

        if (!string.IsNullOrEmpty(text))
        {
            var span = new LayoutInline(tree, null, tree.Styles.CreateAnonymous(container.Style, StyleDisplay.Inline)) { Parent = container };
            span.Add(new LayoutText(tree, null, span.Style, text));
            container.Add(span);
        }

        host.Add(container);
        return host;
    }

    // The alternative text, or else the title. The result is null if an image has neither of them.
    // A button always has a text, because the user would not find it otherwise.
    public static string? FindText(Element image, FieldTexts texts)
    {
        var text = image.GetAttribute(HtmlAttribute.Alt) ?? image.GetAttribute(HtmlAttribute.Title);
        return image is InputElement
            ? text ?? image.GetAttribute(HtmlAttribute.Value) ?? texts.Submit
            : text;
    }

    // An image with a known size keeps its place even if its text is missing. Old documents do so
    // in all cases.
    private static bool HasFrame(LayoutTree tree, Element image, ComputedStyle style, StyleLength width, StyleLength height)
    {
        var hasSize = style.LogicalAspectRatio is not null
            ? !width.IsAuto || !height.IsAuto
            : !width.IsAuto && !height.IsAuto;
        return hasSize && (tree.IsQuirksMode || string.IsNullOrEmpty(image.GetAttribute(HtmlAttribute.Alt)));
    }

    private static bool IsSmall(StyleLength width, StyleLength height)
    {
        return (width.IsPixels && width.Number < SmallestFrameSize) || (height.IsPixels && height.Number < SmallestFrameSize);
    }

    // An empty alternative text means that the image is only a decoration.
    private static bool RepresentsNothing(Element image, string? text)
    {
        var hasSource = !string.IsNullOrEmpty(image.GetAttribute(HtmlAttribute.Src));
        return hasSource
            ? text is ""
            : string.IsNullOrEmpty(text);
    }
}
