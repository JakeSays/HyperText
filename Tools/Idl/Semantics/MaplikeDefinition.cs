// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>maplike&lt;K, V&gt;</c>. Declares that the interface behaves as a map, which obliges the
/// binding to add <c>size</c>, <c>get</c>, <c>has</c>, iteration, and — unless
/// <see cref="ReadOnly"/> — <c>set</c>, <c>delete</c> and <c>clear</c>.
/// </summary>
internal sealed class MaplikeDefinition : MemberDefinition
{
    public required TypeReference KeyType { get; init; }

    public required TypeReference ValueType { get; init; }

    public bool ReadOnly { get; init; }

    public MaplikeDefinition()
    {
    }

    [SetsRequiredMembers]
    public MaplikeDefinition(SourceLocation location, TypeReference keyType,
        TypeReference valueType, ImmutableArray<ExtendedAttribute> extendedAttributes,
        bool readOnly)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        ExtendedAttributes = extendedAttributes;
        ReadOnly = readOnly;
    }

    public override string ToString() => "maplike";
}
