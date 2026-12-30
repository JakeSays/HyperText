// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// Base of every syntax node. Nodes are immutable once constructed and carry the position of the
/// first token of the construct they were parsed from.
/// </summary>
internal abstract class SyntaxNode
{
    public required SourceLocation Location { get; init; }
}
