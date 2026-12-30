// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// One parsed file — the grammar's <c>Definitions</c> start symbol, which the spec calls an IDL
/// fragment. Several documents together form the input to lowering, because a name may be defined
/// in one file and used in another.
/// </summary>
internal sealed class DocumentSyntax : SyntaxNode, IEnumerable<DefinitionSyntax>
{
    public required ImmutableArray<DefinitionSyntax> Definitions { get; init; }

    public DocumentSyntax()
    {
    }

    [SetsRequiredMembers]
    public DocumentSyntax(SourceLocation location, ImmutableArray<DefinitionSyntax> definitions)
    {
        Location = location;
        Definitions = definitions;
    }

    public IEnumerator<DefinitionSyntax> GetEnumerator()
    {
        return ((IEnumerable<DefinitionSyntax>)Definitions).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
