// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperText.Css.Syntax;

// The input of all CSS parsers. They are recursive, and one token of lookahead is enough for most
// of the grammar.
//
// Where it is not enough, a parser remembers the position and goes back to it. That repeats work,
// so it should be rare. The position must be in the same block, and the boundaries must be the same
// as before.
//
// A block starts with a bracket or a function. Only a scope can enter it, and the stream has an end
// there. Outside of a scope, a block counts as one unit that the stream can only skip.
internal sealed class CssTokenStream
{
    private readonly CssTokenizer _tokenizer;

    // The parsers are recursive, so a block that is deeper than this appears empty to them.
    private readonly int _maximumDepth;
    private int _depth;

    // One entry for each tentative block that is open. The value is true after the block was
    // completed.
    private readonly List<bool> _tentativeBlocks = [];

    // The parts of the text that came from the function "attr()". They must not become a part of a
    // URI.
    private ImmutableArray<CssSourceRange> _attributeRanges;

    // The kinds of tokens that count as the end. Each has one bit.
    private ulong _boundaries = GetFlag(CssTokenKind.EndOfFile);
    private CssToken _next;
    private bool _hasNext;

    // The place after the last token that was read. The next token can start later, after a
    // comment.
    public int Position { get; private set; }

    public int NextStart
    {
        get
        {
            EnsureNext();
            return _tokenizer.TokenStart;
        }
    }

    public bool IsAtEnd
    {
        get
        {
            EnsureNext();
            return IsEnd(_next);
        }
    }

    public CssTokenStream(string source, int position = 0)
        : this(source, position, CssParserOptions.Default, [])
    {
    }

    public CssTokenStream(string source, int position, CssParserOptions options, ImmutableArray<CssSourceRange> attributeRanges)
    {
        _tokenizer = new CssTokenizer(source, position);
        _attributeRanges = attributeRanges;
        _maximumDepth = options.MaximumBlockDepth;
        Position = position;
    }

    // Starts again with another text.
    public void Reset(string source)
    {
        _tokenizer.Reset(source, 0);
        _depth = 0;
        _tentativeBlocks.Clear();
        _attributeRanges = [];
        _boundaries = GetFlag(CssTokenKind.EndOfFile);
        _hasNext = false;
        Position = 0;
    }

    public ReadOnlySpan<char> GetText(int start, int length)
    {
        return _tokenizer.GetText(start, length);
    }

    // Adds everything that the original text lacks at the end of the input. The result has the same
    // meaning in another place.
    public string GetCompleteText(ReadOnlySpan<char> text)
    {
        EnsureNext();
        return CssUnfinishedText.Complete(text, _tokenizer.IsAtEnd);
    }

    public bool ContainsAttributeText(CssSourceRange range)
    {
        foreach (var attributeRange in _attributeRanges)
        {
            if (attributeRange.Overlaps(range))
            {
                return true;
            }
        }

        return false;
    }

    // The next token. The reference is valid until the stream moves.
    public ref readonly CssToken Peek()
    {
        EnsureNext();
        return ref _next;
    }

    public CssToken Read()
    {
        EnsureNext();
        Debug.Assert(_next.BlockKind is CssBlockKind.None, "Only a scope can enter or leave a block.");
        return ReadRaw();
    }

    // Also reads the start and the end of blocks, for code that does not need the structure.
    public CssToken ReadRaw()
    {
        EnsureNext();
        _hasNext = false;
        Position = _tokenizer.Position;
        return _next;
    }

    public void SkipWhiteSpace()
    {
        while (Peek().Kind is CssTokenKind.WhiteSpace)
        {
            ReadRaw();
        }
    }

    public CssToken ReadAndSkipWhiteSpace()
    {
        var token = Read();
        SkipWhiteSpace();
        return token;
    }

    public CssToken ReadRawAndSkipWhiteSpace()
    {
        var token = ReadRaw();
        SkipWhiteSpace();
        return token;
    }

    // Skips a comment that is directly after the last token. The next token must not have been
    // requested yet.
    public bool SkipComment()
    {
        Debug.Assert(!_hasNext, "The next token already skipped the comments.");
        var token = _tokenizer.ReadTokenOrComment();
        if (token.Kind is not CssTokenKind.Comment)
        {
            _next = token;
            _hasNext = true;
            return false;
        }

        Position = _tokenizer.Position;
        return true;
    }

    // Stops at the end of the block or the text, or in front of one of these kinds. Those inside of
    // other blocks do not count.
    public void SkipUntil(params ReadOnlySpan<CssTokenKind> kinds)
    {
        var ends = _boundaries;
        foreach (var kind in kinds)
        {
            ends |= GetFlag(kind);
        }

        EnsureNext();
        if (IsEnd(_next, ends))
        {
            return;
        }

        var depth = 0;
        do
        {
            depth += GetDepthChange(_next);
            _next = _tokenizer.ReadToken();
        }
        while (_next.Kind is not CssTokenKind.EndOfFile && (depth > 0 || !IsEnd(_next, ends)));

        Position = _tokenizer.TokenStart;
    }

    // Goes back to an earlier value of "Position".
    public void Restore(int position)
    {
        EnsureNext();
        if (Position == position)
        {
            return;
        }

        Position = position;
        _next = _tokenizer.Restore(_next, position);
    }

    // The next token must be the start of a block.
    public CssBlockScope EnterBlock()
    {
        return new CssBlockScope(this, EnterNextBlock());
    }

    public CssTentativeBlockScope EnterTentativeBlock()
    {
        EnsureNext();
        var start = Position;
        var outerBoundaries = EnterNextBlock();
        _tentativeBlocks.Add(false);
        return new CssTentativeBlockScope(this, outerBoundaries, start, _tentativeBlocks.Count - 1);
    }

    public CssBoundaryScope AddBoundary(CssTokenKind kind)
    {
        var scope = new CssBoundaryScope(this, _boundaries);
        _boundaries |= GetFlag(kind);
        return scope;
    }

    public CssUnicodeRangeScope AllowUnicodeRanges(bool areAllowed)
    {
        var scope = new CssUnicodeRangeScope(this, _tokenizer.AllowsUnicodeRanges);
        ChangeUnicodeRanges(areAllowed);
        return scope;
    }

    // The next methods are for the scopes only.

    public void LeaveBlock(ulong outerBoundaries)
    {
        EnsureNext();
        var depth = 1 + GetDepthChange(_next);
        while (depth > 0 && _next.Kind is not CssTokenKind.EndOfFile)
        {
            _next = _tokenizer.ReadToken();
            depth += GetDepthChange(_next);
        }

        _hasNext = false;
        Position = _tokenizer.Position;
        _boundaries = outerBoundaries;
        _depth--;
    }

    public bool CompleteBlock(ulong outerBoundaries, int index)
    {
        Debug.Assert(!_tentativeBlocks[index], "The block was completed before.");
        EnsureNext();
        if (_next.Kind is not CssTokenKind.EndOfFile && _next.BlockKind is not CssBlockKind.End)
        {
            return false;
        }

        ReadRaw();
        _boundaries = outerBoundaries;
        _tentativeBlocks[index] = true;
        return true;
    }

    public void LeaveTentativeBlock(ulong outerBoundaries, int start, int index)
    {
        if (!_tentativeBlocks[index])
        {
            // The tokenizer still counts the block as open, and going back to its start opens it a
            // second time.
            EnsureNext();
            _next = _tokenizer.Restore(_next, start);
            _tokenizer.LeaveBlock();
            Position = start;
        }

        _tentativeBlocks.RemoveAt(index);
        _boundaries = outerBoundaries;
        _depth--;
    }

    public void RestoreBoundaries(ulong boundaries)
    {
        _boundaries = boundaries;
    }

    public void ChangeUnicodeRanges(bool areAllowed)
    {
        _tokenizer.AllowsUnicodeRanges = areAllowed;
        if (_hasNext)
        {
            // The next token can be another one now.
            _next = _tokenizer.Restore(_next, _tokenizer.TokenStart);
        }
    }

    private static ulong GetFlag(CssTokenKind kind)
    {
        return 1UL << (int)kind;
    }

    private static int GetDepthChange(in CssToken token)
    {
        return token.BlockKind switch
        {
            CssBlockKind.None => 0,
            CssBlockKind.Start => 1,
            CssBlockKind.End => -1,
            _ => throw new ArgumentOutOfRangeException(nameof(token), token.BlockKind, "The kind is not defined."),
        };
    }

    private void EnsureNext()
    {
        if (!_hasNext)
        {
            _next = _tokenizer.ReadToken();
            _hasNext = true;
        }
    }

    // The boundaries of the caller do not apply inside of the block. The result are those
    // boundaries.
    private ulong EnterNextBlock()
    {
        EnsureNext();
        Debug.Assert(_next.BlockKind is CssBlockKind.Start, "The next token does not start a block.");
        ReadRaw();
        var outerBoundaries = _boundaries;
        _boundaries = GetFlag(CssTokenKind.EndOfFile);
        _depth++;
        if (_depth > _maximumDepth)
        {
            SkipUntil();
        }

        return outerBoundaries;
    }

    private bool IsEnd(in CssToken token)
    {
        return IsEnd(token, _boundaries);
    }

    private static bool IsEnd(in CssToken token, ulong ends)
    {
        return token.BlockKind is CssBlockKind.End || (ends & GetFlag(token.Kind)) != 0;
    }
}
