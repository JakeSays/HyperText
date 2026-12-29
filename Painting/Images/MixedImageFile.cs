// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using Std.Html.Layout.Boxes;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;
using Std.Html.Style;

namespace Std.Html.Painting.Images;

// Two images on top of each other, both partly transparent. The amount is that of the second one, from 0 to 1.
internal sealed class MixedImageFile : ImageFile
{
    private readonly StyleImage _first;
    private readonly StyleImage _second;
    private readonly float _amount;
    private readonly ComputedStyle _style;
    private readonly RenderingLimits _limits;

    // Whether at least one of the images is a file with a size of its own.
    public bool HasFile => _first.HasFile || _second.HasFile;

    public MixedImageFile(StyleImage first, StyleImage second, float amount, ComputedStyle style, RenderingLimits limits)
    {
        _first = first;
        _second = second;
        _amount = amount;
        _style = style;
        _limits = limits;
    }

    // The size is between those of both images. A single color does not have any influence on it.
    public override ReplacedContent CreateContent(float density)
    {
        if (_first.IsColor || _second.IsColor)
        {
            var other = _first.IsColor
                ? _second
                : _first;
            return other.NaturalSize.Scale(1 / density, this);
        }

        var first = _first.NaturalSize;
        var second = _second.NaturalSize;
        var size = first.HasSameSize(second)
            ? first
            : ReplacedContent.Mix(first, second, _amount, this);
        return size.Scale(1 / density, this);
    }

    public override PaintImage? GetImage(Vector2 size, float zoom, bool isDark)
    {
        if (size is not { X: > 0, Y: > 0 })
        {
            return null;
        }

        var area = PaintRect.FromSize(0, 0, size.X, size.Y);
        var list = new DisplayListBuilder(_limits);
        list.BeginLayer(1);
        list.BeginLayer(1 - _amount);
        _first.Draw(list, _style, area);
        list.Restore();
        list.BeginLayer(_amount, PaintBlendMode.Add);
        _second.Draw(list, _style, area);
        list.Restore();
        list.Restore();
        return new DrawnImage(list.Build(), size.X, size.Y);
    }
}
