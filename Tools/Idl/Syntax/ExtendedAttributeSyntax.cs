// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One entry of an extended attribute list, such as <c>[Exposed=(Window,Worker)]</c>. The spec
/// gives ten concrete forms; each is a separate node type deriving from this one.
/// </summary>
/// <remarks>
/// The grammar's own <c>ExtendedAttribute</c> production accepts any balanced run of tokens. The
/// ten named forms are what the spec asks implementations to accept, so the parser recognizes those
/// and reports anything else rather than carrying token soup forward.
/// </remarks>
internal abstract class ExtendedAttributeSyntax : SyntaxNode
{
    public required Identifier Name { get; init; }
}
