using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Backgrounds;

// One of the images of a background or of a mask, with its place and size.
internal sealed class BackgroundLayer
{
    public CssValue Image { get; }

    public StyleLength PositionX { get; }

    public StyleLength PositionY { get; }

    // The width and the height. Both are "auto" if the value is "contain" or "cover".
    public StyleLength Width { get; }

    public StyleLength Height { get; }

    // The word "contain" or "cover", or null for a size.
    public CssValueKeyword? SizeKeyword { get; }

    public CssValueKeyword RepeatX { get; }

    public CssValueKeyword RepeatY { get; }

    public CssValueKeyword Origin { get; }

    public CssValueKeyword Clip { get; }

    // Whether the image is also visible in the text if it is only visible in the place of the border.
    public bool IncludesText { get; private set; }

    public bool IsFixed { get; private set; }

    // Whether the image moves with the content if the user scrolls the box.
    public bool IsLocal { get; private set; }

    // For a mask, this combines the layer with those below.
    public PaintBlendMode BlendMode { get; private set; }

    // Whether the drawn area is that of the whole box, even if the image is smaller and does not repeat. The operation of a mask also changes the empty places
    // around its image.
    public bool FillsArea { get; private set; }

    // What the opacity of a mask comes from: "alpha", "luminance", or "match-source"
    public CssValueKeyword MaskMode { get; private set; }

    private BackgroundLayer(
        CssValue image,
        CssValue positionX,
        CssValue positionY,
        CssValue size,
        CssValue repeat,
        CssValueKeyword origin,
        CssValueKeyword clip)
    {
        Image = image;
        PositionX = StyleLength.Create(positionX);
        PositionY = StyleLength.Create(positionY);
        switch (size)
        {
            case CssPairValue pair:
                Width = StyleLength.Create(pair.First);
                Height = StyleLength.Create(pair.Second);
                break;
            case CssKeywordValue { Keyword: CssValueKeyword.Contain or CssValueKeyword.Cover } keyword:
                Width = StyleLength.Auto;
                Height = StyleLength.Auto;
                SizeKeyword = keyword.Keyword;
                break;
            default:
                Width = StyleLength.Auto;
                Height = StyleLength.Auto;
                break;
        }

        var repeatValue = repeat as CssRepeatValue;
        RepeatX = repeatValue?.Horizontal ?? CssValueKeyword.Repeat;
        RepeatY = repeatValue?.Vertical ?? CssValueKeyword.Repeat;
        Origin = origin;
        Clip = clip;
    }

    // Whether at least one of the layers has an image.
    public static bool HasImage(ComputedStyle style)
    {
        return CountImages(style.Background.BackgroundImage) > 0;
    }

    public static int CountImages(CssValue images)
    {
        if (images is not CssListValue list)
        {
            return images is CssKeywordValue
                ? 0
                : 1;
        }

        var count = 0;
        foreach (var image in list.Values)
        {
            count += CountImages(image);
        }

        return count;
    }

    // Whether the background is visible at all.
    public static bool HasBackground(ComputedStyle style)
    {
        return HasImage(style) || style.Resolve(style.Background.BackgroundColor).Alpha > 0;
    }

    // The layers from the top to the bottom. The background color belongs to the last one.
    public static List<BackgroundLayer> Create(BackgroundStyleGroup style)
    {
        var layers = new List<BackgroundLayer>();
        var images = style.BackgroundImage;
        for (var i = 0; i < CountLayers(images); i++)
        {
            var attachment = FindKeyword(style.BackgroundAttachment, i, CssValueKeyword.Scroll);
            var layer = new BackgroundLayer(
                FindItem(images, i),
                FindItem(style.BackgroundPositionX, i),
                FindItem(style.BackgroundPositionY, i),
                FindItem(style.BackgroundSize, i),
                FindItem(style.BackgroundRepeat, i),
                FindKeyword(style.BackgroundOrigin, i, CssValueKeyword.PaddingBox),
                FindClip(style, i))
            {
                IncludesText = FindItem(style.BackgroundClip, i) is CssPairValue,
                IsFixed = attachment is CssValueKeyword.Fixed,
                IsLocal = attachment is CssValueKeyword.Local,
                BlendMode = BlendModes.Create(FindKeyword(style.BackgroundBlendMode, i, CssValueKeyword.Normal)),
            };
            layers.Add(layer);
        }

        return layers;
    }

    // The layers of a mask from the top to the bottom.
    public static List<BackgroundLayer> CreateMask(EffectStyleGroup style)
    {
        var layers = new List<BackgroundLayer>();
        var images = style.MaskImage;
        var count = CountLayers(images);
        for (var i = 0; i < count; i++)
        {
            // Nothing is below the last layer, so its operation does not have an effect.
            var blendMode = i == count - 1
                ? PaintBlendMode.Normal
                : BlendModes.CreateComposite(FindKeyword(style.MaskComposite, i, CssValueKeyword.Add));
            var layer = new BackgroundLayer(
                FindItem(images, i),
                FindItem(style.WebkitMaskPositionX, i),
                FindItem(style.WebkitMaskPositionY, i),
                FindItem(style.MaskSize, i),
                FindItem(style.MaskRepeat, i),
                FindKeyword(style.MaskOrigin, i, CssValueKeyword.BorderBox),
                FindKeyword(style.MaskClip, i, CssValueKeyword.BorderBox))
            {
                BlendMode = blendMode,
                FillsArea = blendMode is not PaintBlendMode.Normal,
                MaskMode = FindKeyword(style.MaskMode, i, CssValueKeyword.MatchSource),
            };
            layers.Add(layer);
        }

        return layers;
    }

    private static int CountLayers(CssValue images)
    {
        return images is CssListValue list
            ? list.Values.Length
            : 1;
    }

    // Lists that are shorter than that of the images start again.
    private static CssValue FindItem(CssValue value, int index)
    {
        return value is CssListValue { Separator: CssListSeparator.Comma } list
            ? list.Values[index % list.Values.Length]
            : value;
    }

    private static CssValueKeyword FindKeyword(CssValue value, int index, CssValueKeyword defaultKeyword)
    {
        return FindItem(value, index) is CssKeywordValue { Keyword: not CssValueKeyword.Initial } keyword
            ? keyword.Keyword
            : defaultKeyword;
    }

    // The combination of the border area and the text is not supported yet, so it counts as the border area.
    private static CssValueKeyword FindClip(BackgroundStyleGroup style, int index)
    {
        return FindItem(style.BackgroundClip, index) is CssPairValue
            ? CssValueKeyword.BorderArea
            : FindKeyword(style.BackgroundClip, index, CssValueKeyword.BorderBox);
    }
}
