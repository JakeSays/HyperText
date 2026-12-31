// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Fragmentation;

// Where the layout of a box or of its lines continues after a break. CSS and Chromium use the same
// word.
internal abstract class BreakToken
{
    // Whether the content only hangs over the end of its container, or floats. The content after it
    // does not wait for it then.
    public abstract bool IsInParallelFlow { get; }
}
