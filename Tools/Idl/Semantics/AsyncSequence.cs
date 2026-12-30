// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary><c>async_sequence&lt;T&gt;</c>.</summary>
internal sealed class AsyncSequence : IdlType
{
    public required TypeReference ElementType { get; init; }

    public AsyncSequence()
    {
    }

    [SetsRequiredMembers]
    public AsyncSequence(TypeReference elementType)
    {
        ElementType = elementType;
    }

    public override string ToString() => $"async_sequence<{ElementType}>";
}
