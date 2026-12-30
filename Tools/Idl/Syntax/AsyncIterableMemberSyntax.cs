// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using HyperText.Idl.Text;

namespace HyperText.Idl.Syntax;

/// <summary>
/// <c>async_iterable&lt;V&gt;</c> or <c>async_iterable&lt;K, V&gt;</c>, optionally followed by an
/// argument list. Not a kind of <see cref="IterableMemberSyntax"/>: the two are separate
/// productions and a consumer asking for one should not match the other.
/// </summary>
internal sealed class AsyncIterableMemberSyntax : InterfaceMemberSyntax
{
    public required TypeUseSyntax? KeyType { get; init; }

    public required TypeUseSyntax ValueType { get; init; }

    /// <summary>
    /// The arguments, or the default (not empty) array when no list was written. An empty list and
    /// an absent one are different: <c>async_iterable&lt;T&gt;()</c> and
    /// <c>async_iterable&lt;T&gt;</c> are both legal. Test with <see cref="HasArgumentList"/>.
    /// </summary>
    public ImmutableArray<ArgumentSyntax> Arguments { get; init; }

    public bool HasArgumentList => !Arguments.IsDefault;

    public AsyncIterableMemberSyntax()
    {
    }

    [SetsRequiredMembers]
    public AsyncIterableMemberSyntax(SourceLocation location, TypeUseSyntax? keyType,
        TypeUseSyntax valueType, ImmutableArray<ArgumentSyntax> arguments,
        ImmutableArray<ExtendedAttributeSyntax> extendedAttributes)
    {
        Location = location;
        KeyType = keyType;
        ValueType = valueType;
        Arguments = arguments;
        ExtendedAttributes = extendedAttributes;
    }
}
