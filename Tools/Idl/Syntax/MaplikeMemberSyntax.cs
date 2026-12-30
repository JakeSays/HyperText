// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>maplike&lt;K, V&gt;</c>, optionally <c>readonly</c>. Both types are required.
/// </summary>
internal sealed class MaplikeMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax KeyType { get; init; }

    public required TypeUseSyntax ValueType { get; init; }

    public bool ReadOnly { get; init; }

    public MaplikeMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public MaplikeMemberSyntax(SourceLocation location, TypeUseSyntax keyType,
        TypeUseSyntax valueType, ImmutableArray<ExtendedAttributeSyntax> extendedAttributes,
        bool readOnly)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
    }
}
