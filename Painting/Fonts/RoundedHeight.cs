// Copyright 2005 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Painting.Fonts;

// The height of a font above and below the baseline, in whole pixels
internal readonly struct RoundedHeight
{
    public float Ascent { get; }

    public float Descent { get; }

    private RoundedHeight(float ascent, float descent)
    {
        Ascent = ascent;
        Descent = descent;
    }

    public static RoundedHeight Create(float exactAscent, float exactDescent, bool hasExactPositions)
    {
        var ascent = MathF.Floor(0.5f + exactAscent);
        var descent = MathF.Floor(exactDescent + 0.5f);

        // Otherwise, the lower edge of letters could be cut off.
        if (hasExactPositions && !OperatingSystem.IsWindows() && !OperatingSystem.IsMacOS() && descent < exactDescent && ascent >= 1)
        {
            descent++;
            ascent--;
        }

        return new RoundedHeight(ascent, descent);
    }
}
