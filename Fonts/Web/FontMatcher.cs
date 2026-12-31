/*
 * Copyright (C) 2017 Apple Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE INC. AND ITS CONTRIBUTORS ``AS IS''
 * AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO,
 * THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL APPLE INC. OR ITS CONTRIBUTORS
 * BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
 * CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
 * SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
 * INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
 * CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF
 * THE POSSIBILITY OF SUCH DAMAGE.
 *
 * Modifications Copyright (c) Jake Helfert.
 */

using System;

namespace HyperText.Fonts.Web;

// Compares the fonts of a family with the wishes of a style. The width is most important, then the
// slant, and then the weight.
internal sealed class FontMatcher
{
    private readonly FontRequest _request;

    // The capabilities of all fonts of the family together
    private readonly FontCapabilities _bounds;

    public FontMatcher(FontRequest request, FontCapabilities bounds)
    {
        _request = request;
        _bounds = bounds;
    }

    public bool IsBetter(FontCapabilities first, FontCapabilities second)
    {
        var widthDifference = FindWidthDistance(first.Width).CompareTo(FindWidthDistance(second.Width));
        if (widthDifference != 0)
        {
            return widthDifference < 0;
        }

        var slantDifference = FindSlantDistance(first.Slant).CompareTo(FindSlantDistance(second.Slant));
        return slantDifference == 0
            ? FindWeightDistance(first.Weight) < FindWeightDistance(second.Weight)
            : slantDifference < 0;
    }

    // Wide text looks for a wider font first, and narrow text for a narrower one.
    private float FindWidthDistance(FontRange width)
    {
        const float NormalWidth = 100;
        var wish = _request.Width;
        return width.Includes(wish)
            ? 0
            : FindDistance(wish, width, _bounds.Width, wish > NormalWidth);
    }

    private float FindSlantDistance(FontRange slant)
    {
        var wish = _request.Slant;
        if (slant.Includes(wish))
        {
            return 0;
        }

        switch (wish)
        {
            case >= FontRequest.ItalicSlant:
                return FindDistance(wish, slant, _bounds.Slant, true);
            case >= 0:
                // A smaller slant is better than a larger one, and both are better than the other
                // direction.
                if (slant.Maximum >= 0 && slant.Maximum < wish)
                {
                    return wish - slant.Maximum;
                }

                return slant.Minimum > wish
                    ? slant.Minimum
                    : Math.Max(wish, _bounds.Slant.Maximum) - slant.Maximum;
            case > -FontRequest.ItalicSlant:
                if (slant.Minimum > wish && slant.Minimum <= 0)
                {
                    return slant.Minimum - wish;
                }

                return slant.Maximum < wish
                    ? -slant.Maximum
                    : slant.Minimum - Math.Min(wish, _bounds.Slant.Minimum);
            default:
                return FindDistance(wish, slant, _bounds.Slant, false);
        }
    }

    // Normal text looks for a slightly bolder font first, then for a lighter one, and then for a
    // bold one.
    private float FindWeightDistance(FontRange weight)
    {
        const float LowerLimit = 400;
        const float UpperLimit = 500;
        var wish = _request.Weight;
        if (weight.Includes(wish))
        {
            return 0;
        }

        if (wish is < LowerLimit or > UpperLimit)
        {
            return FindDistance(wish, weight, _bounds.Weight, wish > UpperLimit);
        }

        if (weight.Minimum > wish && weight.Minimum <= UpperLimit)
        {
            return weight.Minimum - wish;
        }

        return weight.Maximum < wish
            ? UpperLimit - weight.Maximum
            : weight.Minimum - Math.Min(wish, _bounds.Weight.Minimum);
    }

    // The distance if one direction is better than the other. Everything in the other direction is
    // farther away than all fonts in this one.
    private static float FindDistance(float wish, FontRange range, FontRange bounds, bool prefersLarger)
    {
        if (prefersLarger)
        {
            return range.Minimum > wish
                ? range.Minimum - wish
                : Math.Max(wish, bounds.Maximum) - range.Maximum;
        }

        return range.Maximum < wish
            ? wish - range.Maximum
            : range.Minimum - Math.Min(wish, bounds.Minimum);
    }
}
