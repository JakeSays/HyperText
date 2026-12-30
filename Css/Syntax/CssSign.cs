// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// The sign in front of a number. ":nth-child(2n+1)" needs it, but ":nth-child(2n 1)" is an error.
internal enum CssSign : byte
{
    None,
    Plus,
    Minus,
}
