// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The parts of backgrounds. A background can have several layers with a comma between them.
internal sealed partial class CssValueReader
{
    private CssValue? ReadBackgroundImage()
    {
        return ReadCommaList(() => ReadImageOrNone());
    }

    private CssValue? ReadSingleImageOrNone()
    {
        return ReadImageOrNone();
    }

    private CssValue? ReadBackgroundAttachment()
    {
        return ReadCommaList(ReadSingleAttachment);
    }

    private CssValue? ReadBackgroundBlendMode()
    {
        return ReadCommaList(() => ReadKeyword(
            CssValueKeyword.Normal,
            CssValueKeyword.Multiply,
            CssValueKeyword.Screen,
            CssValueKeyword.Overlay,
            CssValueKeyword.Darken,
            CssValueKeyword.Lighten,
            CssValueKeyword.ColorDodge,
            CssValueKeyword.ColorBurn,
            CssValueKeyword.HardLight,
            CssValueKeyword.SoftLight,
            CssValueKeyword.Difference,
            CssValueKeyword.Exclusion,
            CssValueKeyword.Hue,
            CssValueKeyword.Saturation,
            CssValueKeyword.Color,
            CssValueKeyword.Luminosity));
    }

    private CssValue? ReadBackgroundClip()
    {
        return ReadCommaList(() => ReadSingleClip(!_isAlias));
    }

    private CssValue? ReadBackgroundOrigin()
    {
        return _isAlias
            ? ReadCommaList(ReadOldBackgroundBox)
            : ReadCommaList(ReadBackgroundBox);
    }

    private CssValue? ReadBackgroundPositionX()
    {
        return ReadCommaList(() => ReadSinglePosition(CssValueKeyword.Left, CssValueKeyword.Right));
    }

    private CssValue? ReadBackgroundPositionY()
    {
        return ReadCommaList(() => ReadSinglePosition(CssValueKeyword.Top, CssValueKeyword.Bottom));
    }

    private CssValue? ReadBackgroundRepeat()
    {
        return ReadCommaList(ReadSingleRepeat);
    }

    private CssValue? ReadBackgroundSize()
    {
        return ReadCommaList(() => ReadSingleBackgroundSize(_isAlias));
    }

    public CssKeywordValue? ReadSingleAttachment()
    {
        return ReadKeyword(CssValueKeyword.Scroll, CssValueKeyword.Fixed, CssValueKeyword.Local);
    }

    public CssKeywordValue? ReadBackgroundBox()
    {
        return ReadKeyword(CssValueKeyword.BorderBox, CssValueKeyword.PaddingBox, CssValueKeyword.ContentBox);
    }

    // The words "text" and "border-area" can appear together in any order.
    public CssValue? ReadSingleClip(bool allowsBorderArea = true)
    {
        if (ReadBackgroundBox() is { } box)
        {
            return box;
        }

        var text = ReadKeyword(CssValueKeyword.Text);
        var borderArea = allowsBorderArea
            ? ReadKeyword(CssValueKeyword.BorderArea)
            : null;
        text ??= ReadKeyword(CssValueKeyword.Text);
        return text is null || borderArea is null
            ? text ?? borderArea
            : new CssPairValue(borderArea, text);
    }

    // The words "repeat-x" and "repeat-y" stand for both directions.
    public CssRepeatValue? ReadSingleRepeat()
    {
        if (SkipKeyword(CssValueKeyword.RepeatX))
        {
            return new CssRepeatValue(CssValueKeyword.Repeat, CssValueKeyword.NoRepeat);
        }

        if (SkipKeyword(CssValueKeyword.RepeatY))
        {
            return new CssRepeatValue(CssValueKeyword.NoRepeat, CssValueKeyword.Repeat);
        }

        if (ReadRepeatKeyword() is not { } horizontal)
        {
            return null;
        }

        var vertical = ReadRepeatKeyword() ?? horizontal;
        return new CssRepeatValue(horizontal.Keyword, vertical.Keyword);
    }

    // In the old property, one length applied to both directions.
    public CssValue? ReadSingleBackgroundSize(bool isOldProperty)
    {
        if (ReadKeyword(CssValueKeyword.Contain, CssValueKeyword.Cover) is { } keyword)
        {
            return keyword;
        }

        if (ReadSizePart() is not { } horizontal)
        {
            return null;
        }

        var automatic = CssKeywordValue.Create(CssValueKeyword.Auto);
        CssValue vertical;
        if (_stream.IsAtEnd && isOldProperty)
        {
            vertical = horizontal;
        }
        else if (ReadSizePart() is { } second)
        {
            vertical = second;
        }
        else if (isOldProperty)
        {
            return horizontal;
        }
        else
        {
            vertical = automatic;
        }

        return horizontal == automatic && vertical == automatic
            ? automatic
            : new CssPairValue(horizontal, vertical, true);

        CssValue? ReadSizePart()
        {
            return ReadKeyword(CssValueKeyword.Auto) ?? ReadLengthOrPercentage(CssNumberRange.NonNegative);
        }
    }

    private CssKeywordValue? ReadRepeatKeyword()
    {
        return ReadKeyword(CssValueKeyword.Repeat, CssValueKeyword.NoRepeat, CssValueKeyword.Round, CssValueKeyword.Space);
    }

    private CssKeywordValue? ReadOldBackgroundBox()
    {
        return ReadBackgroundBox() ?? ReadKeyword(CssValueKeyword.Border, CssValueKeyword.Padding, CssValueKeyword.Content);
    }

    // A side, an offset, or an offset from a side.
    private CssValue? ReadSinglePosition(CssValueKeyword start, CssValueKeyword end)
    {
        if (ReadKeyword(CssValueKeyword.Center) is { } center)
        {
            return center;
        }

        var side = ReadKeyword(start, end);
        var offset = ReadLengthOrPercentage(CssNumberRange.All);
        return side is null || offset is null
            ? side ?? offset
            : new CssPairValue(side, offset);
    }
}
