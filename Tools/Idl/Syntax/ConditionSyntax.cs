// Copyright (c) Jake Helfert
// Licensed under the MIT License.

namespace HyperText.Idl.Syntax;

/// <summary>
/// The test written on a <c>#if</c>, <c>#ifdef</c>, <c>#ifndef</c> or <c>#elif</c> line. Not part
/// of WebIDL: the conditional directives are an extension this dialect carries, so nothing here
/// corresponds to a production in the grammar.
/// </summary>
internal abstract class ConditionSyntax : SyntaxNode
{
}
