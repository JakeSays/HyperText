// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Style.Formulas;

// How much smaller the font of an index or exponent is than that of the formula. Fonts for formulas
// contain this for the first two levels.
internal readonly struct ScriptScale
{
    private const float UsualScale = 0.71f;

    // The size of the usual text is one.
    private readonly float _firstLevel;
    private readonly float _secondLevel;

    // Some fonts contain a zero, which is not a useful size.
    public ScriptScale(float firstLevel, float secondLevel)
    {
        _firstLevel = firstLevel == 0
            ? UsualScale
            : firstLevel;
        _secondLevel = secondLevel == 0
            ? UsualScale * UsualScale
            : secondLevel;
    }

    // The factor between two levels, which are values of the property "math-depth". The scale is
    // null if the font does not define one.
    public static float FindFactor(ScriptScale? scale, int parentDepth, int depth)
    {
        if (depth == parentDepth)
        {
            return 1;
        }

        var outerDepth = int.Min(parentDepth, depth);
        var innerDepth = int.Max(parentDepth, depth);
        var remainingLevels = innerDepth - outerDepth;
        var factor = 1f;
        if (scale is { } known)
        {
            if (outerDepth <= 0 && innerDepth >= 2)
            {
                factor = known._secondLevel;
                remainingLevels -= 2;
            }
            else if (outerDepth == 1)
            {
                factor = known._secondLevel / known._firstLevel;
                remainingLevels--;
            }
            else if (innerDepth == 1)
            {
                factor = known._firstLevel;
                remainingLevels--;
            }
        }

        factor = (float)(factor * Math.Pow(UsualScale, remainingLevels));
        return depth < parentDepth
            ? 1 / factor
            : factor;
    }
}
