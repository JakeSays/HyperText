// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Syntax;

/// <summary>
/// A constant or default value. The grammar reaches these through <c>DefaultValue</c> and
/// <c>ConstValue</c>; a constant admits only the boolean, float and integer forms, which is a
/// restriction the parser applies rather than one the node hierarchy expresses.
/// </summary>
internal abstract class LiteralSyntax : SyntaxNode
{
}
