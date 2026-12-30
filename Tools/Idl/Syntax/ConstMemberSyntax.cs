// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>const unsigned short NODE_TYPE = 1;</c>. The grammar's <c>ConstType</c> is narrower than a
/// general type — a primitive or an identifier, with no <c>?</c> and no extended attributes — which
/// the parser enforces.
/// </summary>
internal sealed class ConstMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax Type { get; init; }

    public required Identifier Name { get; init; }

    public required LiteralSyntax Value { get; init; }

    public ConstMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public ConstMemberSyntax(SourceLocation location, TypeUseSyntax type, Identifier name,
        LiteralSyntax value, ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        Type = type;
        Name = name;
        Value = value;
        ExtendedAttributes = extendedAttributes;
    }
}
