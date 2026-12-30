// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>callback interface Name { … };</c>. The grammar admits only constants and regular operations
/// as members, and no partial form.
/// </summary>
internal sealed class CallbackInterfaceDefinitionSyntax : DefinitionSyntax
{
    public required Identifier Name { get; init; }

    public required ImmutableArray<InterfaceMemberSyntax> Members { get; init; }

    public CallbackInterfaceDefinitionSyntax()
    {
    }

    [SetsRequiredMembers]
    public CallbackInterfaceDefinitionSyntax(SourceLocation location, Identifier name,
        ImmutableArray<InterfaceMemberSyntax> members,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Name = name;
        Members = members;
        ExtendedAttributes = extendedAttributes;
    }
}
