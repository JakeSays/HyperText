// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Parsing;

/// <summary>
/// What a token is. The five lexical terminals the spec defines, the end-of-input marker, 17
/// punctuators, the 32 words that steer the grammar, and <see cref="Hash"/>, which belongs to this
/// dialect rather than to WebIDL.
/// </summary>
/// <remarks>
/// Type names are deliberately absent. <c>DOMString</c> and <c>ArrayBuffer</c> name types, and a
/// type is reached the way a user-declared one is: as an identifier the parser recognizes in type
/// position. Classifying them here would take that decision away from the only code that knows
/// which position it is in, and it is what makes a perfectly ordinary <c>DOMString string</c>
/// unparseable — the name is not in type position, so nothing about it is a type.
///
/// The grammar says the same thing. <c>ArgumentName</c> is <c>ArgumentNameKeyword | identifier</c>,
/// and the 24 words <c>ArgumentNameKeyword</c> lists are every one of them a declaration keyword.
/// No type name appears among them, and none had to: a type name in a name position was never
/// anything but an identifier, so there was nothing to admit back.
///
/// What stays is the words that have to be distinguished before the parser knows what it is reading
/// at all — the definition and member introducers — plus the six literals. Those are in the same
/// order as the terminals extracted from <c>Grammar/WebIdlGrammar.txt</c>, so the two can be
/// compared line by line. The one deliberate departure is <see cref="NegativeInfinity"/>, which
/// sorts with the punctuation but reads better beside <see cref="Infinity"/>.
/// </remarks>
internal enum TokenKind
{
    /// <summary>Past the last token. The lexer produces one and then stops.</summary>
    EndOfFile,

    Identifier,
    IntegerLiteral,
    DecimalLiteral,
    StringLiteral,

    /// <summary>
    /// The grammar's <c>other</c> terminal: one character that is neither whitespace nor
    /// alphanumeric and is not a recognized punctuator. Legal only inside the balanced-token body
    /// of an extended attribute.
    /// </summary>
    Other,

    /// <summary>
    /// A <c>#</c> that opens a conditional directive, meaning it is the first non-whitespace
    /// character on its line. Not part of WebIDL — it belongs to the conditional extension this
    /// dialect carries — so it sits outside both the punctuator and keyword ranges. A <c>#</c>
    /// anywhere else on a line is <see cref="Other"/>, as the spec would have it.
    /// </summary>
    Hash,

    OpenParen,
    CloseParen,
    OpenBracket,
    CloseBracket,
    OpenBrace,
    CloseBrace,
    Comma,
    Colon,
    Semicolon,
    Period,
    Ellipsis,
    LessThan,
    GreaterThan,
    Equals,
    QuestionMark,
    Asterisk,
    Minus,

    Infinity,
    NegativeInfinity,
    Nan,
    AsyncIterable,
    Attribute,
    Callback,
    Const,
    Constructor,
    Deleter,
    Dictionary,
    Enum,
    False,
    Getter,
    Includes,
    Inherit,
    Interface,
    Iterable,
    Maplike,
    Mixin,
    Namespace,
    Null,
    Optional,
    Or,
    Partial,
    ReadOnly,
    Required,
    Setlike,
    Setter,
    Static,
    Stringifier,
    True,
    Typedef,
}
