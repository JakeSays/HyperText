// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// Chooses the best place to stop after a kind of scrolling. Some kinds have a direction, for
// example a key, and others just end somewhere.
internal abstract class SnapStrategy
{
    private readonly PhysicalOffset _currentPosition;

    // Whether the areas at which the content has stopped before are the best ones, as long as they
    // still exist.
    public virtual bool PrefersTargets => false;

    // Whether positions in the other direction are only possible if there is nothing else.
    public virtual bool HasDirection => true;

    // Whether an area with "scroll-snap-stop: always" is never skipped.
    public virtual bool RespectsStops => false;

    protected SnapStrategy(PhysicalOffset currentPosition)
    {
        _currentPosition = currentPosition;
    }

    public double FindCurrentPosition(bool isHorizontal)
    {
        return FindPart(_currentPosition, isHorizontal);
    }

    // Whether the content has moved in this direction, so that it has to find a new place there.
    public abstract bool Includes(bool isHorizontal);

    // Where the content would stop in a box that lacks areas
    public abstract double FindIntendedPosition(bool isHorizontal);

    // The best position is the closest one to this position.
    public abstract double FindBasePosition(bool isHorizontal);

    public abstract bool IsValid(bool isHorizontal, double position);

    // Whether a position is better than all others that lack this feature, even if they are closer.
    public abstract bool IsPreferred(bool isHorizontal, double position);

    public virtual bool Allows(SnapArea area, bool isHorizontal)
    {
        return area.FindAlignment(isHorizontal) is not SnapAlignment.None;
    }

    // Chooses between the closest position and the intended one, at which an area fills the visible
    // part. Each of them can be null.
    public abstract SnapCandidate? Choose(SnapCandidate? closest, SnapCandidate? covering);

    // Compares two positions with both directions. The result is negative if the first one is
    // better, and zero if both are equally good.
    public virtual int Compare(Vector2 first, Vector2 second)
    {
        var basePosition = FindBasePosition();
        return (first - basePosition).LengthSquared().CompareTo((second - basePosition).LengthSquared());
    }

    protected static double FindPart(PhysicalOffset offset, bool isHorizontal)
    {
        return isHorizontal
            ? offset.Left.ToDouble()
            : offset.Top.ToDouble();
    }

    protected Vector2 FindBasePosition()
    {
        return new Vector2((float)FindBasePosition(true), (float)FindBasePosition(false));
    }
}
