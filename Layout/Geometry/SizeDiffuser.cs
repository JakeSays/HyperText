// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Geometry;

// Divides a size into equal shares. The remainder of the division goes to some of them, evenly spread, so that the sum is
// exactly the size.
internal sealed class SizeDiffuser
{
    private readonly long _step;
    private readonly long _threshold;
    private long _position;
    private long _nextThreshold;
    private long _count;

    // The size of a share before it gets a part of the remainder
    public LayoutUnit BaseSize { get; }

    public SizeDiffuser(LayoutUnit size, int count)
    {
        BaseSize = size / count;
        _step = (long)(size.RawValue % count) * 2;
        _threshold = (long)count * 2;
        _nextThreshold = count;
        _count = count;
    }

    // Nothing to divide
    public SizeDiffuser()
    {
    }

    // The next share. After the last one, all others are zero.
    public LayoutUnit Next()
    {
        if (_count == 0)
        {
            return LayoutUnit.Zero;
        }

        _count--;
        _position += _step;
        if (_position < _nextThreshold)
        {
            return BaseSize;
        }

        _nextThreshold += _threshold;
        return BaseSize.AddPart();
    }
}
