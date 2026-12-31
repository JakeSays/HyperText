using System.Globalization;
using HyperText.Dom;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Attributes;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// Stands for an image that the host has not downloaded: a frame with a small picture and the
// alternative text. If the message defines the size of the image, the frame has the same size, so
// nothing moves when the image arrives.
internal static class ImagePlaceholder
{
    private const float IconSize = 16;
    private const float LargeIconSize = 24;

    // The larger icon needs an image with this many pixels in both directions.
    private const float LargeImageSize = 96;

    // A smaller image is often only a line or a distance, so a frame would disturb the design.
    private const float SmallestFrameSize = 18;

    // The same for an image with an alternative text, which is more than a decoration.
    private const float SmallestNamedSize = 8;

    // Many programs send emoji as images, which are smaller than this and whose text is the
    // character itself.
    private const float LargestEmojiSize = 48;

    // Creates the box for the image, whose tag contains the rest of the information.
    public static LayoutContainer Create(LayoutTree tree, Element image, ComputedStyle style, bool needsLayoutWidth)
    {
        var width = SizeAttributes.FindPixels(image, HtmlAttribute.Width);
        var height = SizeAttributes.FindPixels(image, HtmlAttribute.Height);
        if (needsLayoutWidth || (width is not null && height is not null) || DefinesSize(style))
        {
            var content = ReplacedContent.CreatePostponed(width ?? 0, height ?? 0);
            return new LayoutReplaced(tree, image, style, content, needsLayoutWidth: needsLayoutWidth);
        }

        var fillsWidth = IsDefinite(style.Box.Width);
        var fillsHeight = style.Box.Height.IsPixels;
        return fillsWidth || fillsHeight
            ? CreateFrame(tree, image, style, fillsWidth, fillsHeight)
            : MissingImage.Create(tree, image, style, tree.Images.PlaceholderIcon);
    }

    // Creates the content for an image with this size. The result is null if the image is too small
    // for it.
    public static LayoutBlock? CreateContent(LayoutReplaced image, LogicalSize size)
    {
        var tree = image.Tree;
        var zoom = image.Style.EffectiveZoom;
        var text = image.Source is Element element
            ? MissingImage.FindText(element, tree.Texts)
            : null;
        var length = LayoutUnit.Min(size.Inline, size.Block).ToSingle() / zoom;
        if (length < LargestEmojiSize && IsCharacter(text) && CreateCharacter(image, text!, size) is { } character)
        {
            return character;
        }

        var box = new LayoutBlock(tree, null, tree.Styles.CreatePlaceholder(image.Style, true), LayoutBoxKind.Flex) { Parent = image };
        if (length < SmallestFrameSize)
        {
            return string.IsNullOrEmpty(text) || length < SmallestNamedSize
                ? null
                : box;
        }

        const float EdgeWidth = GeneratedStyles.PlaceholderBorder + GeneratedStyles.PlaceholderPadding;
        var edges = LayoutUnit.FromPixels(EdgeWidth * zoom);
        var innerSize = size.Shrink(new BoxStrut(edges, edges, edges, edges));
        var iconSize = length < LargeImageSize
            ? float.Min(IconSize, length - (2 * EdgeWidth))
            : LargeIconSize;
        var textBlock = CreateText(box, text, innerSize);

        // The icon makes way for a text that is too wide for the rest of the line.
        var iconRoom = LayoutUnit.FromPixels((iconSize + GeneratedStyles.PlaceholderGap) * zoom);
        if (textBlock is null || Measure(textBlock, innerSize).Minimum + iconRoom <= innerSize.Inline)
        {
            box.Add(CreateIcon(box, iconSize));
        }

        if (textBlock is not null)
        {
            box.Add(textBlock);
        }

        return box;
    }

    // Whether the width and the height of the image do not depend on its file.
    private static bool DefinesSize(ComputedStyle style)
    {
        var width = style.Box.Width;
        var height = style.Box.Height;
        return style.LogicalAspectRatio is not null
            ? IsDefinite(width) || IsDefinite(height)
            : IsDefinite(width) && height.IsPixels;
    }

    private static bool IsDefinite(StyleLength length)
    {
        return length.IsPixels || length.HasPercentage;
    }

    // The box for an image with only a width or only a height. The rest of its size is that of the
    // text until the file arrives.
    private static LayoutBlock CreateFrame(LayoutTree tree, Element image, ComputedStyle style, bool fillsWidth, bool fillsHeight)
    {
        var host = new LayoutBlock(tree, image, tree.Styles.CreateMissingImage(style, style.Box.Width, style.Box.Height, true));
        var box = new LayoutBlock(tree, null, tree.Styles.CreatePlaceholder(host.Style, fillsWidth, fillsHeight), LayoutBoxKind.Flex) { Parent = host };
        box.Add(CreateIcon(box, IconSize));
        var text = MissingImage.FindText(image, tree.Texts);
        if (!string.IsNullOrEmpty(text))
        {
            box.Add(CreateText(box, text, null));
        }

        host.Add(box);
        return host;
    }

    // Whether the text is a single character, which can consist of several code points.
    private static bool IsCharacter(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) && StringInfo.GetNextTextElementLength(text) == text.Length;
    }

    // Displays only a character. Its font becomes smaller if there is not enough place. The result
    // is null if the text is not visible at all.
    private static LayoutBlock? CreateCharacter(LayoutReplaced image, string text, LogicalSize size)
    {
        var tree = image.Tree;
        var style = tree.Styles.CreatePlaceholder(image.Style, false);
        var box = new LayoutBlock(tree, null, style, LayoutBoxKind.Flex) { Parent = image };
        var width = Measure(CreateText(box, text, null), size).Maximum;
        var lineHeight = style.GetLineHeight(tree.Fonts.GetMetrics(style));
        if (width <= LayoutUnit.Zero || lineHeight <= LayoutUnit.Zero || size.IsEmpty)
        {
            return null;
        }

        var scale = float.Min(size.Inline.ToSingle() / width.ToSingle(), size.Block.ToSingle() / lineHeight.ToSingle());
        if (scale < 1)
        {
            style = tree.Styles.CreateWithFontSize(style, style.Font.FontSize * scale);
            box = new LayoutBlock(tree, null, style, LayoutBoxKind.Flex) { Parent = image };
        }

        box.Add(CreateText(box, text, null));
        return box;
    }

    // The text with as many lines as there is place for. The result is null if a line or a word
    // does not fit.
    private static LayoutBlock? CreateText(LayoutBlock box, string? text, LogicalSize size)
    {
        var lineHeight = box.Style.GetLineHeight(box.Tree.Fonts.GetMetrics(box.Style));
        if (string.IsNullOrEmpty(text) || lineHeight <= LayoutUnit.Zero || lineHeight > size.Block)
        {
            return null;
        }

        var block = CreateText(box, text, (int)(size.Block.ToSingle() / lineHeight.ToSingle()));
        return Measure(block, size).Minimum <= size.Inline
            ? block
            : null;
    }

    private static LayoutBlock CreateText(LayoutBlock box, string text, int? lineCount)
    {
        var block = new LayoutBlock(box.Tree, null, box.Tree.Styles.CreatePlaceholderText(box.Style, lineCount)) { Parent = box };
        block.Add(new LayoutText(box.Tree, null, block.Style, text));
        return block;
    }

    private static LayoutReplaced CreateIcon(LayoutBlock box, float size)
    {
        var style = box.Tree.Styles.CreatePlaceholderIcon(box.Style, size);
        return new LayoutReplaced(box.Tree, null, style, box.Tree.Images.PlaceholderIcon ?? ReplacedContent.Missing);
    }

    private static MinMaxSizes Measure(LayoutBlock text, LogicalSize size)
    {
        var direction = text.Style.Direction;
        var space = new ConstraintSpaceBuilder(direction, true) { AvailableSize = size }.Build();
        return text.ComputeMinMaxSizes(direction, ContentSizeKind.Content, space).Sizes;
    }
}
