// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// While this exists, text such as "U+26" is a single token.
internal readonly ref struct CssUnicodeRangeScope
{
    private readonly CssTokenStream _stream;
    private readonly bool _wereAllowed;

    public CssUnicodeRangeScope(CssTokenStream stream, bool wereAllowed)
    {
        _stream = stream;
        _wereAllowed = wereAllowed;
    }

    public void Dispose()
    {
        _stream.ChangeUnicodeRanges(_wereAllowed);
    }
}
