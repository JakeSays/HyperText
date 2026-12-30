// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Semantics;

/// <summary>
/// <c>async_iterable&lt;V&gt;</c> or <c>async_iterable&lt;K, V&gt;</c>, optionally taking
/// arguments.
/// </summary>
/// <remarks>
/// <see cref="Parameters"/> left at its default rather than empty means no argument list was
/// written at all, which differs from an empty one: <c>async_iterable&lt;T&gt;</c> and
/// <c>async_iterable&lt;T&gt;()</c> are both legal and not the same. **Check
/// <see cref="HasParameterList"/> before touching it** — a default <c>ImmutableArray</c> throws on
/// length, indexing and enumeration rather than behaving as empty.
/// </remarks>
internal sealed class AsyncIterableDefinition : MemberDefinition
{
    public TypeReference? KeyType { get; init; }

    public required TypeReference ValueType { get; init; }

    public ImmutableArray<ParameterDefinition> Parameters { get; init; }

    public bool HasParameterList => !Parameters.IsDefault;

    public AsyncIterableDefinition()
    {
    }

    [SetsRequiredMembers]
    public AsyncIterableDefinition(SourceLocation location, TypeReference? keyType,
        TypeReference valueType, ImmutableArray<ParameterDefinition> parameters,
        ImmutableArray<ExtendedAttribute> extendedAttributes)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        Parameters = parameters;
        ExtendedAttributes = extendedAttributes;
    }

    public override string ToString() => "async_iterable";
}
