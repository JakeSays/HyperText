// Copyright 2019 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Fragmentation;

// How good a place for a break is, from the worst to the best. The best one wins, and among equal
// ones the last.
internal enum BreakAppeal : byte
{
    // Nothing separates the content on both sides, for example before the first child of a box.
    LastResort,

    // The property "break-before", "break-after" or "break-inside" has the value "avoid".
    ViolatingBreakAvoid,

    // Fewer lines remain together than "orphans" or "widows" demand.
    ViolatingOrphansAndWidows,

    Perfect,
}
