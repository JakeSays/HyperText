// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// Whether a token starts or ends a block. A bracket that does not have a counterpart is an ordinary
// token.
internal enum CssBlockKind : byte
{
    None,
    Start,
    End,
}
