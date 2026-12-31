// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Layout.Text;

// The classes of characters for the space beside punctuation marks. See
// https://drafts.csswg.org/css-text-4/#text-spacing-classes.
internal enum PunctuationKind : byte
{
    Other,

    // The visible part is on the right side of its square, as in "「".
    Open,

    // The visible part is on the left side of its square, as in "」".
    Close,

    // The visible part is in the middle of its square, as in "・".
    Middle,

    // Parentheses that do not fill a square, as in "(" and ")"
    NarrowOpen,
    NarrowClose,

    // The font decides about the class of all others: full stops and commas, colons, semicolons and
    // quotation marks.
    Dot,
    Colon,
    Semicolon,
    OpenQuote,
    CloseQuote,
}
