// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Fragmentation;

// The result of looking for a break before or inside of a child
internal enum BreakStatus : byte
{
    // The child stays, and the layout goes on.
    Continue,

    // The child moves to the next page, and the layout of the container ends.
    BrokeBefore,

    // The child does not fit, but an earlier place is a better one for the break. The layout starts
    // again and ends there.
    NeedsEarlierBreak,

    // The box hides everything below its end, so its content must not lead to another page. The
    // layout starts again and ignores the end of the page.
    DisablesFragmentation,
}
