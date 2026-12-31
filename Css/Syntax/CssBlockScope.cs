// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// The content of a block. Whatever happens inside, the stream continues after the end of the block
// when the scope ends.
internal readonly ref struct CssBlockScope
{
    private readonly CssTokenStream _stream;
    private readonly ulong _outerBoundaries;

    public CssBlockScope(CssTokenStream stream, ulong outerBoundaries)
    {
        _stream = stream;
        _outerBoundaries = outerBoundaries;
    }

    public void Dispose()
    {
        _stream.LeaveBlock(_outerBoundaries);
    }
}
