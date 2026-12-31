// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using HyperText.Idl.Text;

namespace HyperText.Idl.Parsing;

/// <summary>
///     One terminal from the lexer. Whitespace and comments never reach here — the spec allows them
///     between any two terminals and discards them.
/// </summary>
internal sealed class Token
{
    public Token(TokenKind kind, SourceDocument document, SourcePosition start, SourcePosition end)
    {
        Kind = kind;
        Document = document;
        Start = start;
        End = end;
    }

    public TokenKind Kind { get; }

    /// <summary>
    ///     The document this token was cut from. Its <c>Path</c> is where diagnostics get the
    ///     file name.
    /// </summary>
    public SourceDocument Document { get; }

    /// <summary>The first character of the token.</summary>
    public SourcePosition Start { get; }

    /// <summary>
    ///     One past the last character, so <see cref="Length" /> is the difference between the two
    ///     offsets. For <see cref="TokenKind.EndOfFile" /> this equals <see cref="Start" />.
    /// </summary>
    public SourcePosition End { get; }

    public int Length => End.Offset - Start.Offset;

    /// <summary>
    ///     The exact source spelling, sliced out of the document rather than copied. A string
    ///     literal keeps its quotes; converting to a value is the parser's job when it builds the
    ///     literal node, which keeps the token lossless for diagnostics. Empty for
    ///     <see cref="TokenKind.EndOfFile" />.
    /// </summary>
    public ReadOnlySpan<char> Text => Document.Slice(Start.Offset, Length);

    /// <summary>
    ///     True for the 32 word terminals. What makes this worth asking is that keywords are legal
    ///     where the grammar expects a name: <c>ArgumentNameKeyword</c> admits 24 of them, and
    ///     <c>AttributeName</c> and <c>OperationName</c> admit more. A parser that rejects every
    ///     keyword in a name position rejects valid IDL.
    ///
    ///     Type names are not among them and never reach here — they arrive as
    ///     <see cref="TokenKind.Identifier" />, which is why they need no admitting.
    /// </summary>
    public bool IsKeyword => Kind is >= TokenKind.Infinity and <= TokenKind.Typedef;

    /// <summary>
    ///     True for the 17 punctuators, and false for the unrecognized-character
    ///     <see cref="TokenKind.Other" />.
    /// </summary>
    public bool IsPunctuator => Kind is >= TokenKind.OpenParen and <= TokenKind.Minus;

    public override string ToString()
    {
        if (Kind == TokenKind.EndOfFile)
        {
            return $"{Document.Path}:{Start}: end of file";
        }

        return $"{Document.Path}:{Start}: {Kind} '{Text}'";
    }
}
