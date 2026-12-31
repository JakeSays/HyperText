// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Syntax;

namespace HyperText.Css.Tests;

// Reads all tokens of a stream. At one place, the reader goes back to an earlier one, but only the
// first time.
internal sealed class RestoringReader
{
    private readonly CssTokenStream _stream;
    private readonly int _target;
    private readonly int _restoreAt;
    private readonly List<CssToken> _tokens = [];
    private bool _hasPassedTarget;
    private bool _isRestored;

    public RestoringReader(string source, int target, int restoreAt)
    {
        _stream = new CssTokenStream(source);
        _target = target;
        _restoreAt = restoreAt;
    }

    public string Read()
    {
        ReadBlock();
        return TokenLog.Describe(_tokens);
    }

    public string ReadWithBoundary(CssTokenKind boundary)
    {
        using (_stream.AddBoundary(boundary))
        {
            return Read();
        }
    }

    private void ReadBlock()
    {
        while (true)
        {
            _hasPassedTarget |= _stream.Position == _target;
            if (_hasPassedTarget && !_isRestored && _stream.Position == _restoreAt)
            {
                _stream.Restore(_target);
                _isRestored = true;
                continue;
            }

            if (_stream.IsAtEnd)
            {
                return;
            }

            if (_stream.Peek().BlockKind is CssBlockKind.Start)
            {
                _tokens.Add(_stream.Peek());
                using (_stream.EnterBlock())
                {
                    ReadBlock();
                    if (_stream.Peek().Kind is not CssTokenKind.EndOfFile)
                    {
                        _tokens.Add(_stream.Peek());
                    }
                }
            }
            else
            {
                _tokens.Add(_stream.Read());
            }
        }
    }
}
