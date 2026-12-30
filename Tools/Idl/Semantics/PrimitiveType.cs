// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Semantics;

/// <summary>
/// The spec's defined term, at index line 5688: "The primitive types are <c>bigint</c>,
/// <c>boolean</c> and the numeric types."
/// </summary>
/// <remarks>
/// Narrower than the syntax tree's <c>PrimitiveSyntax</c>, which also carries <c>object</c>,
/// <c>symbol</c> and <c>undefined</c> because they lex the same way. Here the spec's grouping wins:
/// those three are neither numeric nor boolean, and the grammar keeps them as separate
/// <c>DistinguishableType</c> alternatives too.
/// </remarks>
internal abstract class PrimitiveType : IdlType
{
}
