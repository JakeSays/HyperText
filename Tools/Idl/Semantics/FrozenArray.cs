// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary><c>FrozenArray&lt;T&gt;</c>: an immutable list, passed by reference.</summary>
internal sealed class FrozenArray : IdlType
{
    public required TypeReference ElementType { get; init; }

    public FrozenArray()
    {
    }

    [SetsRequiredMembers]
    public FrozenArray(TypeReference elementType)
    {
        ElementType = elementType;
    }

    public override string ToString() => $"FrozenArray<{ElementType}>";
}
