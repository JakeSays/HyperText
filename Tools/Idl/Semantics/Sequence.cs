// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;

namespace HyperText.Idl.Semantics;

/// <summary><c>sequence&lt;T&gt;</c>: a passed-by-value list.</summary>
internal sealed class Sequence : IdlType
{
    public required TypeReference ElementType { get; init; }

    public Sequence()
    {
    }

    [SetsRequiredMembers]
    public Sequence(TypeReference elementType)
    {
        ElementType = elementType;
    }

    public override string ToString() => $"sequence<{ElementType}>";
}
