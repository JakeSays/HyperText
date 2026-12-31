// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// Finds the closest place after the content has moved to any position, for example with the thumb
// of a scroll bar, with a link, or with the End key.
internal sealed class EndSnapStrategy : SnapStrategy
{
    private readonly bool _includesHorizontal;
    private readonly bool _includesVertical;

    public override bool PrefersTargets { get; }

    public override bool HasDirection => false;

    // After a layout, the content follows the areas at which it has stopped before.
    public EndSnapStrategy(PhysicalOffset position)
        : base(position)
    {
        _includesHorizontal = true;
        _includesVertical = true;
        PrefersTargets = true;
    }

    public EndSnapStrategy(PhysicalOffset position, bool includesHorizontal, bool includesVertical)
        : base(position)
    {
        _includesHorizontal = includesHorizontal;
        _includesVertical = includesVertical;
    }

    public override bool Includes(bool isHorizontal)
    {
        return isHorizontal
            ? _includesHorizontal
            : _includesVertical;
    }

    public override double FindIntendedPosition(bool isHorizontal)
    {
        return FindCurrentPosition(isHorizontal);
    }

    public override double FindBasePosition(bool isHorizontal)
    {
        return FindCurrentPosition(isHorizontal);
    }

    public override bool IsValid(bool isHorizontal, double position)
    {
        return Includes(isHorizontal);
    }

    public override bool IsPreferred(bool isHorizontal, double position)
    {
        return true;
    }

    public override SnapCandidate? Choose(SnapCandidate? closest, SnapCandidate? covering)
    {
        return covering ?? closest;
    }
}
