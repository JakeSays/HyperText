// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>iterable&lt;V&gt;</c> or <c>iterable&lt;K, V&gt;</c>. Written with one type it is a value
/// iterator and <see cref="KeyType"/> is null; written with two it is a pair iterator. Which of the
/// two was written follows from the arity alone, so the collapse of the grammar's
/// <c>OptionalType</c> costs nothing.
/// </summary>
internal sealed class IterableMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax? KeyType { get; init; }

    public required TypeUseSyntax ValueType { get; init; }

    public IterableMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public IterableMemberSyntax(SourceLocation location, TypeUseSyntax? keyType,
        TypeUseSyntax valueType, ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
    }
}
