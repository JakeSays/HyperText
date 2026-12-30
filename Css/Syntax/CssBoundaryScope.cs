// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// While this exists, a certain kind of token counts as the end of the text. This does not apply inside of blocks: with a
// semicolon as the boundary, only the last one in "a[1;2;3]b;c" counts.
internal readonly ref struct CssBoundaryScope
{
    private readonly CssTokenStream _stream;
    private readonly ulong _outerBoundaries;

    public CssBoundaryScope(CssTokenStream stream, ulong outerBoundaries)
    {
        _stream = stream;
        _outerBoundaries = outerBoundaries;
    }

    public void Dispose()
    {
        _stream.RestoreBoundaries(_outerBoundaries);
    }
}
