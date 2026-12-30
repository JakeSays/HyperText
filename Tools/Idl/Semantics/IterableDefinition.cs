// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>iterable&lt;V&gt;</c> or <c>iterable&lt;K, V&gt;</c>. A value iterator when
/// <see cref="KeyType"/> is null, a pair iterator otherwise.
/// </summary>
internal sealed class IterableDefinition : MemberDefinition
{
    public TypeReference? KeyType { get; init; }

    public required TypeReference ValueType { get; init; }

    public IterableDefinition()
    {
    }

    [SetsRequiredMembers]
    public IterableDefinition(SourceLocation location, TypeReference? keyType,
        TypeReference valueType, ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => "iterable";
}
