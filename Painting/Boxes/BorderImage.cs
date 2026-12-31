// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Syntax;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// An image in the place of a border, from the property "border-image". The old property
// "-webkit-mask-box-image" has the same parts.
internal sealed class BorderImage
{
    private const double FullPercentage = 100;
    private static readonly CssSidesValue NoOffsets = new([CssNumericValue.Create(0, CssUnit.Number)]);
    private static readonly CssSidesValue UsualWidths = new([CssNumericValue.Create(1, CssUnit.Number)]);
    private static readonly CssSidesValue AutomaticWidths = new([CssKeywordValue.Create(CssValueKeyword.Auto)]);
    private static readonly CssImageSliceValue UsualSlice = new(new CssSidesValue([CssNumericValue.Create(FullPercentage, CssUnit.Percentage)]), false);
    private static readonly CssImageSliceValue WholeImage = new(NoOffsets, true);

    private readonly CssSidesValue _outsets;

    public StyleImage Image { get; }

    public CssImageSliceValue Slice { get; }

    public CssSidesValue Widths { get; }

    // How the image fills the upper and the lower side, and how it fills the other two.
    public CssValueKeyword RepeatX { get; }

    public CssValueKeyword RepeatY { get; }

    private BorderImage(StyleImage image, CssImageSliceValue slice, CssSidesValue widths, CssSidesValue outsets, CssPairValue? repeat)
    {
        _outsets = outsets;
        Image = image;
        Slice = slice;
        Widths = widths;
        RepeatX = FindKeyword(repeat?.First);
        RepeatY = FindKeyword(repeat?.Second);
    }

    // Returns null if the style does not contain an image, or if the host has not delivered it yet.
    // The usual border is visible then.
    public static BorderImage? Find(ComputedStyle style, ImageProvider images)
    {
        var border = style.Border;
        return StyleImage.Find(border.BorderImageSource, style, images) is { } image
            ? new BorderImage(
                image,
                border.BorderImageSlice as CssImageSliceValue ?? UsualSlice,
                border.BorderImageWidth as CssSidesValue ?? UsualWidths,
                border.BorderImageOutset as CssSidesValue ?? NoOffsets,
                border.BorderImageRepeat as CssPairValue)
            : null;
    }

    // The same for a value with all parts of an image
    public static BorderImage? Find(ComputedStyle style, ImageProvider images, CssBorderImageValue value)
    {
        return value.Source is not null && StyleImage.Find(value.Source, style, images) is { } image
            ? new BorderImage(image, value.Slice ?? WholeImage, value.Width ?? AutomaticWidths, value.Outset ?? NoOffsets, value.Repeat)
            : null;
    }

    public static BorderImage? FindMask(ComputedStyle style, ImageProvider images)
    {
        var effect = style.Effect;
        return StyleImage.Find(effect.WebkitMaskBoxImageSource, style, images) is { } image
            ? new BorderImage(
                image,
                effect.WebkitMaskBoxImageSlice as CssImageSliceValue ?? WholeImage,
                effect.WebkitMaskBoxImageWidth as CssSidesValue ?? AutomaticWidths,
                effect.WebkitMaskBoxImageOutset as CssSidesValue ?? NoOffsets,
                effect.WebkitMaskBoxImageRepeat as CssPairValue)
            : null;
    }

    public static bool HasMask(ComputedStyle style)
    {
        return style.Effect.WebkitMaskBoxImageSource is not CssKeywordValue;
    }

    // Finds the number of a side, or null if its value is something else, such as a length.
    public static float? FindNumber(CssValue value)
    {
        return value is CssNumericValue { Unit: CssUnit.Number or CssUnit.Integer } number
            ? (float)number.Number
            : null;
    }

    // How far the image is outside of the box. A number stands for multiples of the border.
    public PhysicalStrut FindOutsets(ComputedStyle style)
    {
        var borders = style.Borders;
        return new PhysicalStrut(
            FindOutset(_outsets.Top, borders.Top),
            FindOutset(_outsets.Right, borders.Right),
            FindOutset(_outsets.Bottom, borders.Bottom),
            FindOutset(_outsets.Left, borders.Left));
    }

    private static LayoutUnit FindOutset(CssValue value, LayoutUnit border)
    {
        var outset = FindNumber(value) is { } number
            ? number * border.ToSingle()
            : StyleLength.Create(value).ToSingle(0);
        return LayoutUnit.FromPixels(outset);
    }

    private static CssValueKeyword FindKeyword(CssValue? value)
    {
        return value is CssKeywordValue keyword
            ? keyword.Keyword
            : CssValueKeyword.Stretch;
    }
}
