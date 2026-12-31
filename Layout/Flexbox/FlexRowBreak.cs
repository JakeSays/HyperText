// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Flexbox;

// Whether the page ends before a whole line of a flexbox. The gap between two lines can be higher
// than a page, so there can be several of these breaks before the same line.
internal enum FlexRowBreak : byte
{
    None,
    First,
    Repeated,
}
