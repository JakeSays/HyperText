// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Syntax;

/// <summary>
/// The grammar's <c>Type</c>. Carries no nullability and no extended attributes of its own:
/// <c>?</c> binds to the individual alternatives that permit it, and attributes are written at the
/// use site, which is <see cref="TypeUseSyntax"/>.
/// </summary>
internal abstract class TypeSyntax : SyntaxNode
{
}
