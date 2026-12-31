// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// The content of a block that possibly has another meaning than the caller expects. Unless
// "Complete" was successful, the stream goes back to the start of the block when the scope ends.
internal readonly ref struct CssTentativeBlockScope
{
    private readonly CssTokenStream _stream;
    private readonly ulong _outerBoundaries;
    private readonly int _start;
    private readonly int _index;

    // The index is the number of tentative blocks around this one.
    public CssTentativeBlockScope(CssTokenStream stream, ulong outerBoundaries, int start, int index)
    {
        _stream = stream;
        _outerBoundaries = outerBoundaries;
        _start = start;
        _index = index;
    }

    // Leaves the block if the stream is at its end. The result is false if there are other tokens
    // left.
    public bool Complete()
    {
        return _stream.CompleteBlock(_outerBoundaries, _index);
    }

    public void Dispose()
    {
        _stream.LeaveTentativeBlock(_outerBoundaries, _start, _index);
    }
}
