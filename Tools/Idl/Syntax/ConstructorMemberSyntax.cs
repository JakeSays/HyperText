// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>constructor(DOMString type);</c>. The only member the grammar admits on an interface but not
/// on a partial interface.
/// </summary>
internal sealed class ConstructorMemberSyntax : InterfaceMemberSyntax
{
    public required ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public ConstructorMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public ConstructorMemberSyntax(SourceLocation location,
        ImmutableArray<ArgumentSyntax> arguments,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Arguments = arguments;
        ExtendedAttributes = extendedAttributes;
    }
}
