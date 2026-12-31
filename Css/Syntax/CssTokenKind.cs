// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Css.Syntax;

// The stream keeps sets of kinds in the bits of a number, so there cannot be more than 64. The
// small type keeps tokens small.
internal enum CssTokenKind : byte
{
    Identifier,
    Function,
    AtKeyword,
    Hash,
    Url,
    BadUrl,
    Delimiter,
    Number,
    Percentage,
    Dimension,

    // "~=", "|=", "^=", "$=" and "*="
    IncludeMatch,
    DashMatch,
    PrefixMatch,
    SuffixMatch,
    SubstringMatch,

    // "||"
    Column,
    UnicodeRange,
    WhiteSpace,

    // "<!--" and "-->", which hide a style sheet from very old browsers.
    CommentOpen,
    CommentClose,
    Colon,
    Semicolon,
    Comma,
    LeftParenthesis,
    RightParenthesis,
    LeftBracket,
    RightBracket,
    LeftBrace,
    RightBrace,
    String,
    BadString,
    EndOfFile,
    Comment,
}
