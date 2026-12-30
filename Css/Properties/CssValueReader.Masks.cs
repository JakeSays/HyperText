// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The parts of masks. They are similar to those of backgrounds.
internal sealed partial class CssValueReader
{
    private CssValue? ReadMaskClip()
    {
        return ReadCommaList(ReadSingleMaskClip);
    }

    private CssValue? ReadMaskOrigin()
    {
        return ReadCommaList(ReadSingleMaskOrigin);
    }

    // Unlike for backgrounds, the old property has the same grammar.
    private CssValue? ReadMaskSize()
    {
        return ReadCommaList(() => ReadSingleBackgroundSize(false));
    }

    private CssValue? ReadMaskMode()
    {
        return ReadCommaList(ReadSingleMaskMode);
    }

    private CssValue? ReadMaskComposite()
    {
        return ReadCommaList(() => ReadSingleMaskComposite(_isAlias));
    }

    public CssKeywordValue? ReadSingleMaskClip()
    {
        return _isAlias
            ? ReadOldBackgroundBox() ?? ReadKeyword(CssValueKeyword.Text)
            : ReadCoordinateBox() ?? ReadKeyword(CssValueKeyword.NoClip);
    }

    public CssKeywordValue? ReadSingleMaskOrigin()
    {
        return _isAlias
            ? ReadOldBackgroundBox()
            : ReadCoordinateBox();
    }

    public CssKeywordValue? ReadSingleMaskMode()
    {
        return ReadKeyword(CssValueKeyword.Alpha, CssValueKeyword.Luminance, CssValueKeyword.MatchSource);
    }

    // The old property has the names of the operations between two images.
    public CssKeywordValue? ReadSingleMaskComposite(bool isOldProperty)
    {
        return isOldProperty
            ? ReadKeyword(
                CssValueKeyword.Clear,
                CssValueKeyword.Copy,
                CssValueKeyword.SourceOver,
                CssValueKeyword.SourceIn,
                CssValueKeyword.SourceOut,
                CssValueKeyword.SourceAtop,
                CssValueKeyword.DestinationOver,
                CssValueKeyword.DestinationIn,
                CssValueKeyword.DestinationOut,
                CssValueKeyword.DestinationAtop,
                CssValueKeyword.Xor,
                CssValueKeyword.PlusLighter)
            : ReadKeyword(CssValueKeyword.Add, CssValueKeyword.Subtract, CssValueKeyword.Intersect, CssValueKeyword.Exclude);
    }
}
